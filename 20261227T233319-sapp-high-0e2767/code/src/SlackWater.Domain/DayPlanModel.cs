namespace SlackWater.Domain;

/// <summary>
/// The harbour and the calls of one day plan in whole 5-minute steps.
/// It is worked out once, so that the search only adds and compares whole numbers.
/// </summary>
internal sealed class DayPlanModel
{
    private readonly IReadOnlyList<HarbourRules> _rules;
    private readonly DateTimeOffset _origin;
    private readonly List<(TimeSpan Offset, TimeSpan Transit)> _grids = [];

    public DayPlanModel(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        _rules = state.Rules;
        _origin = calls.Min(call => call.Visit.RequestedArrival);
        Calls = calls;
        Berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
        FreeArrivals = FindFreeArrivals(new HarbourCheck(state));
        Variants = FindVariants();
        GridSteps = Variants
            .SelectMany(variants => variants)
            .Max(variant => Math.Max(variant.EntryEnd.Step, variant.ExitEnd.Step)) + ArrivalGrid.Count;
    }

    public IReadOnlyList<DayCall> Calls { get; }

    /// <summary>The berths in the order in which a tie between them is decided.</summary>
    public IReadOnlyList<Berth> Berths { get; }

    /// <summary>For each call and berth the arrivals that the water, the closures and the fixed stays allow.</summary>
    public StepSet[][] FreeArrivals { get; }

    /// <summary>For each call its variants in order of arrival.</summary>
    public CallVariant[][] Variants { get; }

    public int GridCount => _grids.Count;

    /// <summary>The length of every transit grid.</summary>
    public int GridSteps { get; }

    private StepSet[][] FindFreeArrivals(HarbourCheck harbour) =>
        [.. Calls.Select(call => FindFreeArrivals(harbour, call.Visit))];

    private StepSet[] FindFreeArrivals(HarbourCheck harbour, Visit visit)
    {
        StepSet[] free = [.. Berths.Select(_ => new StepSet(ArrivalGrid.Count))];
        for (var step = 0; step < ArrivalGrid.Count; step++)
        {
            var check = harbour.At(visit, ArrivalGrid.Arrival(visit, step));
            if (check.ChannelViolations().Any())
            {
                continue;
            }

            for (var berth = 0; berth < free.Length; berth++)
            {
                if (!check.BerthViolations(Berths[berth]).Any())
                {
                    free[berth].Add(new StepRange(step, step));
                }
            }
        }

        return free;
    }

    private CallVariant[][] FindVariants()
    {
        var drafts = Calls.SelectMany(FindDrafts).ToArray();
        return [.. drafts
            .Select((draft, id) => new CallVariant(id, draft.Call, draft.Arrivals, draft.EntryEnd, draft.ExitEnd)
            {
                BlockedEnds = [.. _grids.Select(grid => BlockedEnds(draft, grid.Offset, grid.Transit))],
                BlockedArrivals = [.. drafts.Select(other => BlockedArrivals(draft, other))],
            })
            .GroupBy(variant => variant.Call)
            .Select(variants => variants.ToArray())];
    }

    private IEnumerable<VariantDraft> FindDrafts(DayCall call, int index) =>
        Enumerable.Range(0, ArrivalGrid.Count)
            .GroupBy(step => _rules.InForceAt(ArrivalGrid.Arrival(call.Visit, step)))
            .Select(steps =>
            {
                var times = VisitTimes.At(call.Visit.RequestedArrival, call.Visit.Stay, steps.Key);
                return new VariantDraft(
                    index,
                    new StepRange(steps.First(), steps.Last()),
                    times,
                    steps.Key,
                    FindTransitEnd(times.Entry.To, steps.Key.Transit),
                    FindTransitEnd(times.Exit.To, steps.Key.Transit));
            });

    private TransitEnd FindTransitEnd(DateTimeOffset end, TimeSpan transit)
    {
        var (step, rest) = Math.DivRem((end - _origin).Ticks, ArrivalGrid.Step.Ticks);
        var grid = (TimeSpan.FromTicks(rest), transit);
        if (!_grids.Contains(grid))
        {
            _grids.Add(grid);
        }

        return new TransitEnd(_grids.IndexOf(grid), (int)step);
    }

    private (StepRange Entry, StepRange Exit) BlockedEnds(VariantDraft ship, TimeSpan offset, TimeSpan transit)
    {
        var start = _origin + offset;
        return (Blocked(ship.Times.Entry), Blocked(ship.Times.Exit));

        StepRange Blocked(Period used) => StepRange.Between(used.From - start, used.To + transit - start);
    }

    private static StepRange BlockedArrivals(VariantDraft ship, VariantDraft other)
    {
        var turnaround = ship.Rules.Turnaround > other.Rules.Turnaround ? ship.Rules.Turnaround : other.Rules.Turnaround;
        var start = other.Times.Stay.From;
        var stay = other.Times.Stay.To - start;
        return StepRange.Between(
            ship.Times.Stay.From - turnaround - stay - start,
            ship.Times.Stay.To + turnaround - start);
    }

    private sealed record VariantDraft(
        int Call,
        StepRange Arrivals,
        VisitTimes Times,
        HarbourRules Rules,
        TransitEnd EntryEnd,
        TransitEnd ExitEnd);
}

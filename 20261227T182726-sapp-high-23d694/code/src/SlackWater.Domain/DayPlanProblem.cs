namespace SlackWater.Domain;

/// <summary>
/// The day plan as a puzzle of steps and berths: which steps each call may take on its own, and which steps a placed call
/// takes away from the others.
/// </summary>
internal sealed class DayPlanProblem
{
    private const int CachedWordLimit = 8_000_000;

    // Finding the clashes with one call costs about as much as looking at this many placed calls.
    private const int WorkToFindClashes = 4;

    private readonly Harbour _harbour;
    private readonly WorkMeter _meter;
    private readonly DayCall[] _calls;
    private readonly ulong[][] _allowed;
    private readonly RuleSpan[][] _ruleSpans;
    private readonly int[] _lowestCosts;
    private readonly ulong[]?[][] _clashes;
    private int _cachedWords;

    public DayPlanProblem(Harbour harbour, IEnumerable<DayCall> calls, WorkMeter meter)
    {
        _harbour = harbour;
        _meter = meter;
        var options = calls
            .Select(call => (Call: call, Allowed: FindAllowedSteps(call.Visit)))
            .Where(option => option.Allowed.Any(word => word != 0))
            .ToArray();
        _calls = [.. options.Select(option => option.Call)];
        _allowed = [.. options.Select(option => option.Allowed)];
        _ruleSpans = [.. _calls.Select(call => RuleSpansOf(call.Visit))];
        _lowestCosts = [.. Enumerable.Range(0, _calls.Length).Select(call => CostOfStep(call, FirstAllowedStep(call)))];
        _clashes = [.. _calls.Select(_ => new ulong[]?[SlotGrid.StepCount])];
    }

    /// <summary>The number of calls that fit somewhere. Any other call is left out whatever the plan is.</summary>
    public int CallCount => _calls.Length;

    public int BerthCount => _harbour.Berths.Count;

    public int PriorityOf(int call) => _calls[call].Priority;

    public int CostOfStep(int call, int step) => DayPlanCost.OfWait(_calls[call].Priority, step * SlotGrid.StepMinutes);

    public int CostOfLeavingOut(int call) => DayPlanCost.OfLeavingOut(_calls[call].Priority);

    public long ArrivalAt(int call, int step) => SlotGrid.ArrivalAt(_calls[call].Visit.RequestedArrival, step);

    /// <summary>The cost of a call when no other added stay is in its way.</summary>
    public int LowestCost(int call) => _lowestCosts[call];

    /// <summary>One <see cref="StepSet"/> for every berth, with the steps at which nothing but another added stay can block the call.</summary>
    public ulong[] AllowedSteps(int call) => _allowed[call];

    public static int ChannelOffset(int call) => call * 2 * StepSet.Words;

    public static int BerthOffset(int call) => ChannelOffset(call) + StepSet.Words;

    public PlannedStay ToStay(int call, int berth, int step)
    {
        var visit = _calls[call].Visit;
        return new PlannedStay(visit.CallId, _harbour.Berths[berth].Code, SlotGrid.ToMoment(ArrivalAt(call, step)), visit.Stay);
    }

    /// <summary>
    /// Two <see cref="StepSet"/>s for every call: the steps it loses because the placed call uses the channel, and those it
    /// loses at the berth of the placed call.
    /// </summary>
    public ulong[] ClashesWith(int placed, int step)
    {
        if (_clashes[placed][step] is { } known)
        {
            return known;
        }

        if (_cachedWords > CachedWordLimit)
        {
            ForgetClashes();
        }

        var clashes = FindClashes(placed, step);
        _clashes[placed][step] = clashes;
        _cachedWords += clashes.Length;
        return clashes;
    }

    private void ForgetClashes()
    {
        foreach (var clashes in _clashes)
        {
            Array.Clear(clashes);
        }

        _cachedWords = 0;
    }

    private ulong[] FindAllowedSteps(Visit visit)
    {
        var allowed = new ulong[_harbour.Berths.Count * StepSet.Words];
        for (var step = 0; step < SlotGrid.StepCount; step++)
        {
            var times = _harbour.TimesOf(SlotGrid.ArrivalAt(visit.RequestedArrival, step), visit.Stay);
            foreach (var berth in _harbour.FittingBerths(visit, times))
            {
                StepSet.Add(allowed, berth * StepSet.Words, step);
            }
        }

        return allowed;
    }

    private int FirstAllowedStep(int call) =>
        Enumerable.Range(0, BerthCount)
            .Select(berth => StepSet.Next(_allowed[call], berth * StepSet.Words, 0))
            .Where(step => step != StepSet.None)
            .Min();

    private RuleSpan[] RuleSpansOf(Visit visit)
    {
        var spans = new List<RuleSpan>();
        for (var step = 0; step < SlotGrid.StepCount; step++)
        {
            var rules = _harbour.TimesOf(SlotGrid.ArrivalAt(visit.RequestedArrival, step), visit.Stay).Rules;
            if (spans.Count > 0 && spans[^1].Rules == rules)
            {
                spans[^1] = spans[^1] with { Last = step };
            }
            else
            {
                spans.Add(new RuleSpan(rules, step, step));
            }
        }

        return [.. spans];
    }

    private ulong[] FindClashes(int placed, int step)
    {
        _meter.Add(_calls.Length * WorkToFindClashes);
        var clashes = new ulong[_calls.Length * 2 * StepSet.Words];
        var times = _harbour.TimesOf(ArrivalAt(placed, step), _calls[placed].Visit.Stay);
        for (var call = 0; call < _calls.Length; call++)
        {
            foreach (var span in _ruleSpans[call])
            {
                AddClashes(clashes, call, span, times);
            }
        }

        return clashes;
    }

    private void AddClashes(ulong[] clashes, int call, RuleSpan span, VisitTimes placed)
    {
        var visit = _calls[call].Visit;
        var inbound = new Period(-span.Rules.Transit.Ticks, 0);
        var outbound = new Period(visit.Stay.Ticks, visit.Stay.Ticks + span.Rules.Transit.Ticks);
        var turnaround = Math.Max(span.Rules.Turnaround.Ticks, placed.Rules.Turnaround.Ticks);
        var alongside = new Period(0, visit.Stay.Ticks).Widen(turnaround);
        Block(ChannelOffset(call), inbound, placed.Inbound);
        Block(ChannelOffset(call), inbound, placed.Outbound);
        Block(ChannelOffset(call), outbound, placed.Inbound);
        Block(ChannelOffset(call), outbound, placed.Outbound);
        Block(BerthOffset(call), alongside, placed.Alongside);

        // A period that is relative to the arrival overlaps a taken one while the arrival is strictly between two moments.
        void Block(int offset, Period relative, Period taken)
        {
            var after = taken.Start - relative.End - visit.RequestedArrival.UtcTicks;
            var before = taken.End - relative.Start - visit.RequestedArrival.UtcTicks;
            var first = Math.Max(span.First, FloorToStep(after) + 1);
            var last = Math.Min(span.Last, -FloorToStep(-before) - 1);
            if (first <= last)
            {
                StepSet.AddRange(clashes, offset, (int)first, (int)last);
            }
        }
    }

    private static long FloorToStep(long ticks) => Math.DivRem(ticks, SlotGrid.StepTicks) is var (steps, rest) && rest < 0 ? steps - 1 : steps;

    private readonly record struct RuleSpan(HarbourRules Rules, int First, int Last);
}

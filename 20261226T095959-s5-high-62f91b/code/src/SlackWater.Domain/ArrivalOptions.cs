namespace SlackWater.Domain;

/// <summary>
/// The arrivals at which one call can be planned while no other waiting call is, earliest first.
/// Berths and options are referred to by index; sets of options are bit sets of <see cref="WordCount"/> words.
/// </summary>
internal sealed class ArrivalOptions
{
    public const int WordBits = 64;
    private const int LastStep = 48 * 60 / StepMinutes;
    private const int StepMinutes = 5;
    private const int CheckEffort = 1500;
    private const int LeftOutMinutes = 4320;
    private const long StepTicks = StepMinutes * TimeSpan.TicksPerMinute;

    private static readonly string[] FixedBerthCodes = [ViolationCodes.BerthLength, ViolationCodes.BerthPower];
    private static readonly string[] BerthCodes = [.. FixedBerthCodes, ViolationCodes.BerthDepth, ViolationCodes.BerthOccupied];

    private readonly DayCall _call;
    private readonly long[] _arrivals;
    private readonly int[] _costs;
    private readonly int[] _firstOptionFromStep;
    private readonly ulong[] _fits;

    public ArrivalOptions(HarbourState state, Berth[] berths, DayCall call, Effort effort)
    {
        _call = call;
        var berthsByStep = FittingBerths(state, berths, call.Visit, effort);
        int[] steps = [.. Enumerable.Range(0, LastStep + 1).Where(step => berthsByStep[step].Count > 0)];
        _arrivals = [.. steps.Select(step => ArrivalAtStep(call.Visit, step).UtcTicks)];
        _costs = [.. steps.Select(step => call.Priority * StepMinutes * step)];
        LowestCost = steps.Length == 0 ? LeftOutCost : _costs[0];
        _firstOptionFromStep = IndexSteps(steps);
        WordCount = (steps.Length + WordBits - 1) / WordBits;
        _fits = new ulong[berths.Length * WordCount];
        for (var option = 0; option < steps.Length; option++)
        {
            foreach (var berth in berthsByStep[steps[option]])
            {
                _fits[(berth * WordCount) + (option / WordBits)] |= 1UL << (option % WordBits);
            }
        }

        RuleRuns = [.. RunsOfEqualRules(state)];
    }

    public Visit Visit => _call.Visit;

    public int Priority => _call.Priority;

    public int Count => _arrivals.Length;

    public int WordCount { get; }

    /// <summary>Neighbouring options that share a version of the rules.</summary>
    public IReadOnlyList<RuleRun> RuleRuns { get; }

    public int LeftOutCost => Priority * LeftOutMinutes;

    public int LowestCost { get; }

    public int CostOf(int option) => _costs[option];

    /// <summary>The planned arrival in UTC ticks.</summary>
    public long ArrivalOf(int option) => _arrivals[option];

    public HarbourRules RulesOf(int option) => RuleRuns.First(run => option < run.End).Rules;

    public ulong FitsAt(int berth, int word) => _fits[(berth * WordCount) + word];

    /// <summary>The first option that arrives at or after the moment, or <see cref="Count"/>.</summary>
    public int FirstFrom(long utcTicks)
    {
        var delay = Math.Clamp(utcTicks - Visit.RequestedArrival.UtcTicks, 0, (LastStep + 1) * StepTicks);
        return _firstOptionFromStep[(delay + StepTicks - 1) / StepTicks];
    }

    private static DateTimeOffset ArrivalAtStep(Visit visit, int step) =>
        visit.RequestedArrival + TimeSpan.FromTicks(step * StepTicks);

    private static List<int>[] FittingBerths(HarbourState state, Berth[] berths, Visit visit, Effort effort)
    {
        var planner = new VisitPlanner();
        int[] suitable = [.. Enumerable.Range(0, berths.Length).Where(berth =>
            !planner.Check(state, visit, berths[berth].Code, visit.RequestedArrival).Intersect(FixedBerthCodes).Any())];
        var berthsByStep = new List<int>[LastStep + 1];
        for (var step = 0; step <= LastStep; step++)
        {
            berthsByStep[step] = [];
            foreach (var berth in suitable)
            {
                effort.Spend(CheckEffort);
                var broken = planner.Check(state, visit, berths[berth].Code, ArrivalAtStep(visit, step));
                if (broken.Count == 0)
                {
                    berthsByStep[step].Add(berth);
                }
                else if (broken.Except(BerthCodes).Any())
                {
                    // Tide, channel and closures are the same for every berth, so no other berth can fit either.
                    break;
                }
            }
        }

        return berthsByStep;
    }

    private static int[] IndexSteps(int[] steps)
    {
        var firstOption = new int[LastStep + 2];
        var option = steps.Length;
        firstOption[LastStep + 1] = option;
        for (var step = LastStep; step >= 0; step--)
        {
            if (option > 0 && steps[option - 1] == step)
            {
                option--;
            }

            firstOption[step] = option;
        }

        return firstOption;
    }

    private IEnumerable<RuleRun> RunsOfEqualRules(HarbourState state)
    {
        HarbourRules[] versions = [.. state.Rules.OrderBy(rules => rules.ValidFrom)];
        for (var version = 0; version < versions.Length; version++)
        {
            var start = FirstFrom(versions[version].ValidFrom.UtcTicks);
            var end = version + 1 < versions.Length ? FirstFrom(versions[version + 1].ValidFrom.UtcTicks) : Count;
            if (start < end)
            {
                yield return new RuleRun(versions[version], start, end);
            }
        }
    }
}

/// <summary>The options from Start up to but not including End.</summary>
internal sealed record RuleRun(HarbourRules Rules, int Start, int End);

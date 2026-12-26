namespace SlackWater.Domain;

/// <summary>The arrivals each call could have at each berth if no other waiting call were planned.</summary>
internal sealed class DayOpenings
{
    public const int StepMinutes = 5;
    public const int StepCount = (LongestDelayMinutes / StepMinutes) + 1;
    public const int WordBits = 64;
    public const int WordCount = (StepCount + WordBits - 1) / WordBits;
    public static readonly TimeSpan Step = TimeSpan.FromMinutes(StepMinutes);
    private const int LongestDelayMinutes = 48 * 60;

    private static readonly string[] UnsuitableBerth = [ViolationCodes.BerthLength, ViolationCodes.BerthPower];
    private static readonly string[] BerthNotFree = [ViolationCodes.BerthDepth, ViolationCodes.BerthOccupied];

    private readonly VisitPlanner _planner = new();
    private readonly HarbourState _state;

    public DayOpenings(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        _state = state;
        Calls = calls;
        Berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
        Rules = RulesInForce(state.Rules, calls);
        Bits = new ulong[calls.Count * Berths.Count * WordCount];
        for (var call = 0; call < calls.Count; call++)
        {
            var suitable = SuitableBerths(calls[call].Visit);
            for (var step = 0; step < StepCount; step++)
            {
                MarkOpenBerths(call, step, suitable);
            }
        }
    }

    public IReadOnlyList<DayCall> Calls { get; }

    public IReadOnlyList<Berth> Berths { get; }

    public IReadOnlyList<HarbourRules> Rules { get; }

    /// <summary>One bit per step, <see cref="WordCount"/> words per berth, all berths of a call together.</summary>
    public ulong[] Bits { get; }

    public static DateTimeOffset ArrivalAt(Visit visit, int step) => visit.RequestedArrival + (step * Step);

    private static List<HarbourRules> RulesInForce(IReadOnlyList<HarbourRules> rules, IReadOnlyList<DayCall> calls)
    {
        var first = calls.Min(call => call.Visit.RequestedArrival);
        var last = calls.Max(call => ArrivalAt(call.Visit, StepCount - 1));
        var ordered = rules.Where(version => version.ValidFrom <= last).OrderBy(version => version.ValidFrom).ToList();
        return ordered[ordered.FindLastIndex(version => version.ValidFrom <= first)..];
    }

    private List<int> SuitableBerths(Visit visit) =>
        [.. Enumerable.Range(0, Berths.Count).Where(berth =>
            !_planner.Check(_state, visit, Berths[berth].Code, visit.RequestedArrival).Intersect(UnsuitableBerth).Any())];

    private void MarkOpenBerths(int call, int step, List<int> suitable)
    {
        var visit = Calls[call].Visit;
        var arrival = ArrivalAt(visit, step);
        foreach (var berth in suitable)
        {
            var violations = _planner.Check(_state, visit, Berths[berth].Code, arrival);
            if (violations.Count == 0)
            {
                Bits[(((call * Berths.Count) + berth) * WordCount) + (step / WordBits)] |= 1UL << (step % WordBits);
            }
            else if (violations.Except(BerthNotFree).Any())
            {
                return;
            }
        }
    }
}

namespace SlackWater.Domain;

/// <summary>Every arrival one call may use when only the fixed stays, the closures and the water are in its way.</summary>
internal sealed class DayPlanOptions
{
    private readonly List<long> arrivals = [];
    private readonly List<int> costs = [];
    private readonly List<HarbourRules> rules = [];
    private readonly List<bool[]> fits = [];

    public DayPlanOptions(HarbourState state, TideTable tides, DayCall call)
    {
        var book = new HarbourBook(state, tides, call.Visit);
        CallId = call.Visit.CallId;
        RequestedArrival = call.Visit.RequestedArrival;
        Stay = call.Visit.Stay;
        CostOfLeavingOut = DayPlanCost.OfLeavingOut(call);
        foreach (var arrival in ArrivalSteps.From(RequestedArrival))
        {
            var cost = DayPlanCost.OfWaiting(call, (int)(arrival - RequestedArrival).TotalMinutes);
            var passage = book.PassageAt(arrival);
            if (!book.ChannelViolations(passage).Any())
            {
                AddWhenABerthFits(arrival, cost, passage, [.. state.Berths.Select(berth => !book.BerthViolations(passage, berth).Any())]);
            }
        }

        Arrivals = [.. arrivals];
        Costs = [.. costs];
        Transits = [.. rules.Select(version => version.Transit.Ticks)];
        Turnarounds = [.. rules.Select(version => version.Turnaround.Ticks)];
        Fits = [.. fits];
        Berths = [.. Enumerable.Range(0, state.Berths.Count).Where(berth => fits.Exists(option => option[berth]))];
        ShortestTransit = Transits.DefaultIfEmpty().Min();
    }

    public Guid CallId { get; }

    public DateTimeOffset RequestedArrival { get; }

    public TimeSpan Stay { get; }

    public int CostOfLeavingOut { get; }

    public int LowestCost => Costs[0];

    public long[] Arrivals { get; }

    public int[] Costs { get; }

    public long[] Transits { get; }

    public long ShortestTransit { get; }

    public long[] Turnarounds { get; }

    /// <summary>Per option, whether each berth of the harbour fits.</summary>
    public bool[][] Fits { get; }

    /// <summary>The berths that fit at least one option.</summary>
    public int[] Berths { get; }

    public int CostOf(int option) => option < 0 ? CostOfLeavingOut : Costs[option];

    /// <summary>The first option after the given one that arrives no earlier than the given moment.</summary>
    public int NextFrom(int option, long arrival)
    {
        var found = Array.BinarySearch(Arrivals, option + 1, Arrivals.Length - option - 1, arrival);
        return found < 0 ? ~found : found;
    }

    private void AddWhenABerthFits(DateTimeOffset arrival, int cost, Passage passage, bool[] berths)
    {
        if (Array.IndexOf(berths, true) >= 0)
        {
            arrivals.Add(arrival.UtcTicks);
            costs.Add(cost);
            rules.Add(passage.Rules);
            fits.Add(berths);
        }
    }
}

namespace SlackWater.Domain;

/// <summary>
/// The arrivals at which a call breaks no rule as long as no other call is added, earliest first.
/// Times are UTC ticks and berths are indexes, because the search compares them millions of times.
/// </summary>
internal sealed class CallOptions
{
    private readonly long _requested;
    private readonly int[] _firstOptionFromStep;

    public CallOptions(DayCall call, IReadOnlyList<ArrivalOption> options, int lastStep)
    {
        Call = call;
        Stay = call.Visit.Stay.Ticks;
        Arrivals = [.. options.Select(option => option.Arrival.UtcTicks)];
        Transits = [.. options.Select(option => option.Rules.Transit.Ticks)];
        Turnarounds = [.. options.Select(option => option.Rules.Turnaround.Ticks)];
        Berths = [.. options.Select(option => option.Berths)];
        _requested = call.Visit.RequestedArrival.UtcTicks;
        Costs = [.. Arrivals.Select(arrival => call.Priority * (arrival - _requested) / TimeSpan.TicksPerMinute)];
        _firstOptionFromStep = [.. Enumerable.Range(0, lastStep + 1)
            .Select(step => Arrivals.Count(arrival => arrival < _requested + (step * DayPlanTerms.Step.Ticks)))];
    }

    public DayCall Call { get; }

    public long Stay { get; }

    public int Count => Arrivals.Length;

    public long[] Arrivals { get; }

    public long[] Transits { get; }

    public long[] Turnarounds { get; }

    public int[][] Berths { get; }

    public long[] Costs { get; }

    public long LeftOutCost => Call.Priority * DayPlanTerms.LeftOutMinutes;

    /// <summary>The first option that arrives at or after the moment, or <see cref="Count"/> when there is none.</summary>
    public int FirstFrom(long moment)
    {
        if (moment <= _requested)
        {
            return 0;
        }

        var step = (moment - _requested + DayPlanTerms.Step.Ticks - 1) / DayPlanTerms.Step.Ticks;
        return step < _firstOptionFromStep.Length ? _firstOptionFromStep[step] : Count;
    }
}

internal sealed record ArrivalOption(DateTimeOffset Arrival, HarbourRules Rules, int[] Berths);

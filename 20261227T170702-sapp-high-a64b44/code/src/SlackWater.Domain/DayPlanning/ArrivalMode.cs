namespace SlackWater.Domain.DayPlanning;

/// <summary>The open arrivals of one call under one version of the rules.</summary>
internal sealed class ArrivalMode(Visit visit, HarbourRules rules, int berthCount)
{
    // Fields, because the search reads them millions of times and a debug build calls every property.
    public readonly long Requested = visit.RequestedArrival.UtcTicks;
    public readonly long Stay = visit.Stay.Ticks;
    public readonly long Turnaround = rules.Turnaround.Ticks;

    public HarbourRules Rules { get; } = rules;

    public long Transit { get; } = rules.Transit.Ticks;

    /// <summary>For each berth, which steps are open.</summary>
    public bool[][] OpenSteps { get; } = [.. Enumerable.Range(0, berthCount).Select(_ => new bool[ArrivalSteps.Count])];

    /// <summary>The inbound transit when the ship arrives at step 0.</summary>
    public Period FirstInbound => new(Requested - Transit, Requested);

    /// <summary>The outbound transit when the ship arrives at step 0.</summary>
    public Period FirstOutbound => new(Requested + Stay, Requested + Stay + Transit);
}

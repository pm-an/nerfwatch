namespace SlackWater.Domain;

public sealed record Berth(string Code, decimal Length, decimal Depth, bool HasShorePower);

public sealed record TidePoint(DateTimeOffset At, decimal Height);

public sealed record Closure(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record HarbourRules(
    DateTimeOffset ValidFrom,
    decimal ChannelDepth,
    decimal UnderKeelClearance,
    decimal BerthClearance,
    TimeSpan Turnaround,
    TimeSpan Transit);

public sealed record Visit(
    Guid CallId,
    decimal VesselLength,
    decimal Draught,
    bool NeedsShorePower,
    DateTimeOffset RequestedArrival,
    TimeSpan Stay);

public sealed record PlannedStay(Guid CallId, string BerthCode, DateTimeOffset Arrival, TimeSpan Stay);

public sealed record Slot(string BerthCode, DateTimeOffset Arrival);

public sealed record HarbourState(
    IReadOnlyList<Berth> Berths,
    IReadOnlyList<TidePoint> Tides,
    IReadOnlyList<HarbourRules> Rules,
    IReadOnlyList<Closure> Closures,
    IReadOnlyList<PlannedStay> PlannedStays);

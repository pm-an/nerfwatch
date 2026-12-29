namespace SlackWater.Domain.Calls;

/// <summary>What a ship asks for.</summary>
public sealed record NewCall(
    string VesselName,
    decimal Length,
    decimal Draught,
    bool NeedsShorePower,
    DateTimeOffset RequestedArrival,
    TimeSpan Stay,
    int Priority);

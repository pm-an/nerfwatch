namespace SlackWater.Domain.Calls;

/// <summary>What a ship asks for when it announces a call.</summary>
public sealed record CallRequest(
    string VesselName,
    decimal Length,
    decimal Draught,
    bool NeedsShorePower,
    DateTimeOffset RequestedArrival,
    int StayMinutes,
    int Priority);

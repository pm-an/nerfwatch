using System.Linq.Expressions;
using SlackWater.Application.Persistence;

namespace SlackWater.Application.Calls;

public sealed record CallResponse(
    Guid Id,
    string VesselName,
    decimal Length,
    decimal Draught,
    bool NeedsShorePower,
    DateTimeOffset RequestedArrival,
    int StayMinutes,
    int Priority,
    CallStatus Status,
    string? PlannedBerth,
    DateTimeOffset? PlannedArrival,
    int Revision)
{
    internal static readonly Expression<Func<ShipCall, CallResponse>> Projection = call => new CallResponse(
        call.PublicId,
        call.VesselName,
        call.Length,
        call.Draught,
        call.NeedsShorePower,
        call.RequestedArrival,
        call.StayMinutes,
        call.Priority,
        call.Status,
        call.PlannedBerth,
        call.PlannedArrival,
        call.Revision);

    internal static readonly Func<ShipCall, CallResponse> From = Projection.Compile();
}

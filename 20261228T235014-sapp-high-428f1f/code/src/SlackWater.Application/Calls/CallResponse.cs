using System.Linq.Expressions;
using SlackWater.Domain.Calls;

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
    private static readonly Func<ShipCall, CallResponse> Convert = Projection.Compile();

    public static Expression<Func<ShipCall, CallResponse>> Projection => call => new CallResponse(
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

    public static CallResponse From(ShipCall call) => Convert(call);
}

using System.Linq.Expressions;
using SlackWater.Domain;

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
    public static Expression<Func<ShipCall, CallResponse>> Projection { get; } = call => new CallResponse(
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

    private static readonly Func<ShipCall, CallResponse> Compiled = Projection.Compile();

    public static CallResponse From(ShipCall call) => Compiled(call);
}

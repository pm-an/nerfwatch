using System.Linq.Expressions;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Common;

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

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason)
{
    public static ClosureResponse Of(HarbourClosure closure) => new(closure.PublicId, closure.From, closure.To, closure.Reason);
}

/// <summary>A stay as a day plan proposes it and as it is sent back to be saved.</summary>
public sealed record DayPlanStay(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

using System.Linq.Expressions;
using SlackWater.Domain;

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
    public static readonly Expression<Func<ShipCall, CallResponse>> Projection = call => new CallResponse(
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

    public static readonly Func<ShipCall, CallResponse> From = Projection.Compile();
}

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason)
{
    public static ClosureResponse Of(ClosureRecord closure) => new(closure.PublicId, closure.From, closure.To, closure.Reason);
}

public sealed record RulesResponse(
    DateTimeOffset ValidFrom,
    decimal ChannelDepth,
    decimal UnderKeelClearance,
    decimal BerthClearance,
    int TurnaroundMinutes,
    int TransitMinutes)
{
    public static RulesResponse Of(HarbourRules rules) => new(
        rules.ValidFrom,
        rules.ChannelDepth,
        rules.UnderKeelClearance,
        rules.BerthClearance,
        (int)rules.Turnaround.TotalMinutes,
        (int)rules.Transit.TotalMinutes);
}

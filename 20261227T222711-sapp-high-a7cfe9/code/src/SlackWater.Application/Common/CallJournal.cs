using System.Globalization;
using System.Text.Json;
using SlackWater.Application.Abstractions;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Common;

/// <summary>Writes the history event and the outbox message that go with a change to a call.</summary>
public sealed class CallJournal(IHarbourDbContext db, TimeProvider time)
{
    public void Record(ShipCall call, CallEventKind kind)
    {
        var now = time.GetUtcNow();
        db.CallEvents.Add(new CallEvent(call, now, kind, Describe(call, kind)));
        var payload = JsonSerializer.Serialize(
            new
            {
                callId = call.PublicId,
                revision = call.Revision,
                status = call.Status.ToString(),
                berth = call.PlannedBerth,
                arrival = call.PlannedArrival,
            });
        db.OutboxMessages.Add(new OutboxMessage(now, $"Call{kind}", payload));
    }

    private static string Describe(ShipCall call, CallEventKind kind) => kind switch
    {
        CallEventKind.Created => string.Create(
            CultureInfo.InvariantCulture, $"Call for {call.VesselName}, requested {call.RequestedArrival:yyyy-MM-dd HH:mm}Z."),
        CallEventKind.Planned => $"Planned {Place(call)}.",
        CallEventKind.Replanned => $"Planned again {Place(call)}.",
        CallEventKind.ClosureAffected => $"A closure overlaps the plan {Place(call)}.",
        CallEventKind.Cancelled => "Cancelled.",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    private static string Place(ShipCall call) => string.Create(
        CultureInfo.InvariantCulture, $"at berth {call.PlannedBerth}, {call.PlannedArrival:yyyy-MM-dd HH:mm}Z");
}

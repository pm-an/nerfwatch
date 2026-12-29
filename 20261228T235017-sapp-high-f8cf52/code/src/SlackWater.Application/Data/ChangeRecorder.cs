using System.Text.Json;
using SlackWater.Domain;

namespace SlackWater.Application.Data;

/// <summary>Adds the history event and the outbox message that go with a change to a call.</summary>
public sealed class ChangeRecorder(IHarbourDb db, TimeProvider time)
{
    public void Record(ShipCall call, CallEventKind kind, string details)
    {
        var at = time.GetUtcNow();
        db.CallEvents.Add(new CallEvent { Call = call, At = at, Kind = kind, Details = details });
        db.OutboxMessages.Add(new OutboxMessage
        {
            Type = $"call.{kind}",
            Payload = JsonSerializer.Serialize(new { callId = call.PublicId, revision = call.Revision, details }),
            OccurredAt = at,
        });
    }
}

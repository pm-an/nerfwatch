using System.Text.Json;
using SlackWater.Domain;

namespace SlackWater.Application.Storage;

/// <summary>Adds the history event and the outbox message of a change. Both are saved together with the change.</summary>
internal sealed class CallJournal(ISlackWaterDb db)
{
    public void Record(CallEvent callEvent)
    {
        var kind = callEvent.Kind.ToString();
        db.CallEvents.Add(callEvent);
        db.OutboxMessages.Add(new OutboxMessage
        {
            At = callEvent.At,
            Kind = kind,
            Payload = JsonSerializer.Serialize(
                new { callId = callEvent.Call.PublicId, revision = callEvent.Call.Revision, kind, callEvent.Details },
                JsonSerializerOptions.Web),
        });
    }
}

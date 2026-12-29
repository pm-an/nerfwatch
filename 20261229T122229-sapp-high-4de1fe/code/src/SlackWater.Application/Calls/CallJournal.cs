using System.Text.Json;
using SlackWater.Application.Data;

namespace SlackWater.Application.Calls;

/// <summary>Adds the history event and the outbox message of a change, to be saved along with it.</summary>
public sealed class CallJournal(IHarbourStore store, TimeProvider time)
{
    public void Record(CallEntity call, CallEventKind kind, string details)
    {
        var now = time.GetUtcNow();
        store.Events.Add(new CallEventEntity { Call = call, At = now, Kind = kind, Details = details });
        store.Outbox.Add(new OutboxMessageEntity
        {
            OccurredAt = now,
            Type = kind,
            Payload = JsonSerializer.Serialize(CallResponse.From(call), JsonSerializerOptions.Web),
        });
    }
}

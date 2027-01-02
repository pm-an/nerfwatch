using System.Text.Json;
using System.Text.Json.Serialization;
using SlackWater.Application.Calls;
using SlackWater.Domain;

namespace SlackWater.Application.Data;

/// <summary>Adds the history event and the outbox message that belong to a change, for the same transaction.</summary>
public sealed class ChangeLog(ISlackWaterDb db, TimeProvider time)
{
    private static readonly JsonSerializerOptions PayloadOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public void Record(ShipCall call, CallEventKind kind, string details)
    {
        var now = time.GetUtcNow();
        db.Events.Add(new CallEvent { Call = call, At = now, Kind = kind, Details = details });
        db.Outbox.Add(new OutboxMessage
        {
            OccurredAt = now,
            Type = kind.ToString(),
            Payload = JsonSerializer.Serialize(CallResponse.From(call), PayloadOptions),
        });
    }
}

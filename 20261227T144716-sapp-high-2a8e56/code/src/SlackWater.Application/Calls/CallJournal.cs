using System.Text.Json;
using System.Text.Json.Serialization;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

/// <summary>Adds the history event and the outbox message of a change, to be saved in the same transaction.</summary>
public sealed class CallJournal(ISlackWaterDb db, TimeProvider clock)
{
    private static readonly JsonSerializerOptions PayloadOptions =
        new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public void Record(ShipCall call, CallEventKind kind, string details)
    {
        var now = clock.GetUtcNow();
        db.CallEvents.Add(new CallEvent { Call = call, At = now, Kind = kind, Details = details });
        db.OutboxMessages.Add(new OutboxMessage
        {
            MessageId = Guid.NewGuid(),
            CreatedAt = now,
            Kind = kind.ToString(),
            Payload = JsonSerializer.Serialize(CallResponse.From(call), PayloadOptions),
        });
    }
}

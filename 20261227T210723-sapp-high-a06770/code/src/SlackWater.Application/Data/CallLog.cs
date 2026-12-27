using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using SlackWater.Application.Calls;
using SlackWater.Domain;

namespace SlackWater.Application.Data;

/// <summary>Adds the history event and the outbox message of a change, to be saved with the change itself.</summary>
public sealed class CallLog(IHarbourDb db, TimeProvider time)
{
    private static readonly JsonSerializerOptions PayloadFormat = new(JsonSerializerDefaults.Web)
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
            Kind = kind,
            Payload = JsonSerializer.Serialize(CallResponse.From(call), PayloadFormat),
        });
    }

    public static string Describe(string berthCode, DateTimeOffset arrival) =>
        string.Create(CultureInfo.InvariantCulture, $"Berth {berthCode}, {arrival.UtcDateTime:yyyy-MM-dd HH:mm} UTC");
}

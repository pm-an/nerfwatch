using System.Text.Json;
using System.Text.Json.Serialization;
using SlackWater.Application.Common;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Data;

/// <summary>A change to a call, for other systems to pick up.</summary>
public sealed class OutboxMessage
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(), new UtcTimeConverter() },
    };

    private OutboxMessage(Guid publicId, DateTimeOffset at, string type, string payload)
    {
        PublicId = publicId;
        At = at;
        Type = type;
        Payload = payload;
    }

    public long Id { get; private set; }

    public Guid PublicId { get; private set; }

    public DateTimeOffset At { get; private set; }

    public string Type { get; private set; }

    public string Payload { get; private set; }

    public static OutboxMessage For(ShipCall call, CallEvent change)
    {
        var payload = JsonSerializer.Serialize(
            new { CallId = call.PublicId, call.Revision, call.Status, call.PlannedBerth, call.PlannedArrival, change.Details },
            _json);
        return new OutboxMessage(Guid.NewGuid(), change.At, $"Call{change.Kind}", payload);
    }
}

using System.Text.Json;
using System.Text.Json.Serialization;
using SlackWater.Domain;

namespace SlackWater.Application.Common;

/// <summary>A message about a changed call, saved with the change so that it cannot get lost.</summary>
public sealed class OutboxMessage
{
    private static readonly JsonSerializerOptions PayloadOptions = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public long Id { get; init; }

    public required Guid MessageId { get; init; }

    public required string Kind { get; init; }

    public required string Payload { get; init; }

    public required DateTimeOffset At { get; init; }

    public static OutboxMessage About(CallEvent callEvent)
    {
        var call = callEvent.Call;
        var payload = new { CallId = call.PublicId, call.Revision, call.Status, call.PlannedBerth, call.PlannedArrival, callEvent.Details };
        return new OutboxMessage
        {
            MessageId = Guid.NewGuid(),
            Kind = callEvent.Kind.ToString(),
            Payload = JsonSerializer.Serialize(payload, PayloadOptions),
            At = callEvent.At,
        };
    }
}

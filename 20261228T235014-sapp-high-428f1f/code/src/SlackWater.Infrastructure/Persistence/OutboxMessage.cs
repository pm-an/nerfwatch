using System.Text.Json;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure.Persistence;

/// <summary>Tells other systems about one change of a call. Saved together with the event it repeats.</summary>
internal sealed class OutboxMessage(Guid callId, DateTimeOffset at, CallEventKind kind, string payload)
{
    public long Id { get; private set; }

    public Guid CallId { get; private set; } = callId;

    public DateTimeOffset At { get; private set; } = at;

    public CallEventKind Kind { get; private set; } = kind;

    public string Payload { get; private set; } = payload;

    public static OutboxMessage For(CallEvent line) =>
        new(line.CallId, line.At, line.Kind, JsonSerializer.Serialize(new { line.Details }, JsonSerializerOptions.Web));
}

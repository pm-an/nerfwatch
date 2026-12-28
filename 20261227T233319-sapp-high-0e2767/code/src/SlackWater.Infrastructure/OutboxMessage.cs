using System.Text.Json;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

/// <summary>News about one change to a call, saved with the change and waiting to be sent.</summary>
public sealed class OutboxMessage
{
    private OutboxMessage()
    {
    }

    public long Id { get; private set; }

    public Guid MessageId { get; private set; }

    public DateTimeOffset At { get; private set; }

    public string Kind { get; private set; } = null!;

    public string Payload { get; private set; } = null!;

    internal static OutboxMessage About(CallEvent change) => new()
    {
        MessageId = Guid.CreateVersion7(change.At),
        At = change.At,
        Kind = change.Kind.ToString(),
        Payload = JsonSerializer.Serialize(
            new { CallId = change.Call.PublicId, change.Call.Revision, change.Details },
            JsonSerializerOptions.Web),
    };
}

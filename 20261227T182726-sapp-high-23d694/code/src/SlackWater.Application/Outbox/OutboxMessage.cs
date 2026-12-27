using System.Text.Json;
using SlackWater.Domain;

namespace SlackWater.Application.Outbox;

/// <summary>News about a call for other systems, saved together with the change it tells about.</summary>
public sealed class OutboxMessage
{
    private OutboxMessage()
    {
    }

    public OutboxMessage(CallEvent change)
    {
        PublicId = Guid.CreateVersion7(change.At);
        CreatedAt = change.At;
        Kind = change.Kind;
        Payload = JsonSerializer.Serialize(
            new { CallId = change.Call.PublicId, Kind = change.Kind.ToString(), change.At, change.Call.Revision, change.Details },
            JsonSerializerOptions.Web);
    }

    public long Id { get; private set; }

    public Guid PublicId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public CallEventKind Kind { get; private set; }

    public string Payload { get; private set; } = "";
}

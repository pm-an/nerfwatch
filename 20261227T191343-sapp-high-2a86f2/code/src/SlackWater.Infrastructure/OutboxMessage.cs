using System.Text.Json;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure;

/// <summary>A change to a call that other systems should hear about, stored in the same transaction as the change.</summary>
internal sealed class OutboxMessage
{
    private OutboxMessage(string kind, string payload) => (Kind, Payload) = (kind, payload);

    public long Id { get; private set; }

    public DateTimeOffset At { get; private set; }

    public string Kind { get; private set; }

    public string Payload { get; private set; }

    public static OutboxMessage About(ShipCall call, CallEvent entry) =>
        new(entry.Kind.ToString(), JsonSerializer.Serialize(new CallChanged(call.PublicId, call.Revision, entry.Details), JsonSerializerOptions.Web))
        {
            At = entry.At,
        };

    private sealed record CallChanged(Guid CallId, int Revision, string Details);
}

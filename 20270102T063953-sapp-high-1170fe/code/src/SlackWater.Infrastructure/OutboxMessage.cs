using System.Text.Json;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure;

/// <summary>A change to a call that other systems can pick up.</summary>
internal sealed class OutboxMessage
{
    private OutboxMessage()
    {
    }

    public OutboxMessage(CallEvent source)
    {
        OccurredAt = source.At;
        Type = $"Call{source.Kind}";
        Payload = JsonSerializer.Serialize(
            new
            {
                callId = source.Call.PublicId,
                revision = source.Call.Revision,
                status = source.Call.Status.ToString(),
                plannedBerth = source.Call.PlannedBerth,
                plannedArrival = source.Call.PlannedArrival,
                details = source.Details,
            });
    }

    public long Id { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public string Type { get; private set; } = string.Empty;

    public string Payload { get; private set; } = string.Empty;
}

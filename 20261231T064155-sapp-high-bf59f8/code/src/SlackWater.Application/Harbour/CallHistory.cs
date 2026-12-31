using System.Globalization;
using System.Text.Json;
using SlackWater.Application.Data;

namespace SlackWater.Application.Harbour;

/// <summary>Writes the event and the outbox message that go with every change to a call.</summary>
public sealed class CallHistory(IHarbourDb db, TimeProvider time)
{
    public void Record(ShipCall call, CallEventKind kind, string details)
    {
        var at = time.GetUtcNow();
        db.CallEvents.Add(new CallEvent { Call = call, At = at, Kind = kind, Details = details });
        db.Outbox.Add(new OutboxMessage
        {
            OccurredAt = at,
            Type = kind.ToString(),
            Payload = JsonSerializer.Serialize(CallResponse.From(call), JsonSerializerOptions.Web),
        });
    }

    public void RecordPlanned(ShipCall call, string berth, DateTimeOffset arrival)
    {
        var kind = call.PlanAt(berth, arrival);
        Record(call, kind, EventTexts.Planned(berth, arrival));
    }
}

internal static class EventTexts
{
    public const string Created = "Call registered.";
    public const string Cancelled = "Call cancelled.";

    public static string Planned(string berth, DateTimeOffset arrival) =>
        string.Create(CultureInfo.InvariantCulture, $"Planned at berth {berth}, {arrival:yyyy-MM-dd HH:mm} UTC.");

    public static string ClosureAffected(DateTimeOffset from, DateTimeOffset to, string reason) =>
        string.Create(CultureInfo.InvariantCulture, $"Closure from {from:yyyy-MM-dd HH:mm} to {to:yyyy-MM-dd HH:mm} UTC: {reason}");
}

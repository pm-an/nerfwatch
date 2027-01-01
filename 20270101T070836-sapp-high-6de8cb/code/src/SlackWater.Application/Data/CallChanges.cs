using System.Globalization;
using System.Text.Json;
using SlackWater.Application.Calls;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Data;

/// <summary>Writes the history event and the outbox message that go with every change to a call.</summary>
internal static class CallChanges
{
    private const string TimeFormat = "yyyy-MM-dd HH:mm 'UTC'";

    private static readonly JsonSerializerOptions PayloadOptions = new(JsonSerializerDefaults.Web);

    public static void RecordCreated(this IHarbourDb db, ShipCall call, DateTimeOffset now) =>
        db.Record(call, CallEventKind.Created, $"Registered, asking to arrive {Format(call.RequestedArrival)}", now);

    public static void RecordPlanned(this IHarbourDb db, ShipCall call, CallEventKind kind, DateTimeOffset now) =>
        db.Record(call, kind, $"Berth {call.PlannedBerth}, arriving {Format(call.PlannedArrival!.Value)}", now);

    public static void RecordClosureAffected(this IHarbourDb db, ShipCall call, string reason, DateTimeOffset now) =>
        db.Record(call, CallEventKind.ClosureAffected, $"A transit falls in a closure: {reason}", now);

    public static void RecordCancelled(this IHarbourDb db, ShipCall call, DateTimeOffset now) =>
        db.Record(call, CallEventKind.Cancelled, "Cancelled", now);

    private static string Format(DateTimeOffset time) =>
        time.UtcDateTime.ToString(TimeFormat, CultureInfo.InvariantCulture);

    private static void Record(
        this IHarbourDb db, ShipCall call, CallEventKind kind, string details, DateTimeOffset now)
    {
        db.Events.Add(new CallEvent { Call = call, At = now, Kind = kind, Details = details });
        db.Outbox.Add(new OutboxMessage
        {
            OccurredAt = now,
            Type = $"call.{kind}",
            Payload = JsonSerializer.Serialize(CallResponse.From(call), PayloadOptions),
        });
    }
}

using System.Globalization;
using System.Text.Json;
using SlackWater.Domain;

namespace SlackWater.Application.Common;

/// <summary>Writes the history event and outbox message of a change, to be saved along with it.</summary>
public sealed class CallJournal(ISlackWaterDb db, TimeProvider time)
{
    public const string CreatedDetails = "Call registered.";
    public const string CancelledDetails = "Call cancelled.";
    private const string MessageType = "call.";

    public static string Planned(string berth, DateTimeOffset arrival) =>
        string.Create(CultureInfo.InvariantCulture, $"Berth {berth}, {arrival:yyyy-MM-dd HH:mm} UTC.");

    public static string Closed(string reason) => $"Closure: {reason}";

    public void Record(ShipCall call, CallEventKind kind, string details)
    {
        var at = time.GetUtcNow();
        var type = MessageType + kind;
        db.Events.Add(new CallEvent { Call = call, At = at, Kind = kind, Details = details });
        db.Outbox.Add(new OutboxMessage
        {
            At = at,
            Type = type,
            Payload = JsonSerializer.Serialize(new { callId = call.PublicId, type, revision = call.Revision, at }),
        });
    }
}

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using SlackWater.Application.Data;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

/// <summary>Notes a change in the history and the outbox, to be saved together with it.</summary>
public sealed class CallJournal(ISlackWaterDb db, TimeProvider time)
{
    private static readonly JsonSerializerOptions PayloadOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public void Record(ShipCall call, CallEventKind kind)
    {
        var at = time.GetUtcNow();
        db.Events.Add(new CallEvent { Call = call, At = at, Kind = kind, Details = Describe(call, kind) });
        db.Outbox.Add(new OutboxMessage
        {
            At = at,
            Type = kind.ToString(),
            Payload = JsonSerializer.Serialize(CallResponse.From(call), PayloadOptions),
        });
    }

    private static string Describe(ShipCall call, CallEventKind kind) => kind switch
    {
        CallEventKind.Created => string.Create(
            CultureInfo.InvariantCulture,
            $"{call.VesselName} asked to arrive {call.RequestedArrival:yyyy-MM-dd HH:mm}Z for {call.StayMinutes} minutes."),
        CallEventKind.Planned or CallEventKind.Replanned => $"Planned at {Plan(call)}.",
        CallEventKind.ClosureAffected => $"A closure overlaps the plan at {Plan(call)}.",
        _ => "Cancelled.",
    };

    private static string Plan(ShipCall call) => string.Create(
        CultureInfo.InvariantCulture,
        $"berth {call.PlannedBerth}, {call.PlannedArrival:yyyy-MM-dd HH:mm}Z");
}

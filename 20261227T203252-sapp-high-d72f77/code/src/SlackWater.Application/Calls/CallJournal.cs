using System.Globalization;
using System.Text.Json;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Entities;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

/// <summary>Writes the history event and the outbox message of a change, to be saved along with it.</summary>
internal static class CallJournal
{
    public static void Record(this ISlackWaterDb db, ShipCall call, CallEventKind kind, DateTimeOffset at)
    {
        db.CallEvents.Add(new CallEvent { Call = call, At = at, Kind = kind, Details = Describe(call, kind) });
        db.OutboxMessages.Add(new OutboxMessage
        {
            OccurredAt = at,
            Type = $"Call{kind}",
            Payload = JsonSerializer.Serialize(CallResponse.From(call), JsonSerializerOptions.Web),
        });
    }

    private static string Describe(ShipCall call, CallEventKind kind) => kind switch
    {
        CallEventKind.Created => $"Requested for {Time(call.RequestedArrival)}, priority {call.Priority}.",
        CallEventKind.Planned or CallEventKind.Replanned => $"Berth {call.PlannedBerth}, arrival {Time(call.PlannedArrival)}.",
        CallEventKind.ClosureAffected => $"A closure hits the plan at berth {call.PlannedBerth}, arrival {Time(call.PlannedArrival)}.",
        CallEventKind.Cancelled => "The call was cancelled.",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    private static string Time(DateTimeOffset? time) => string.Create(CultureInfo.InvariantCulture, $"{time:yyyy-MM-dd HH:mm} UTC");
}

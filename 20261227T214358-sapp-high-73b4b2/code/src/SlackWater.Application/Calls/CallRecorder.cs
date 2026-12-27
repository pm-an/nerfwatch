using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using SlackWater.Application.Persistence;

namespace SlackWater.Application.Calls;

/// <summary>Adds the history event and the outbox message of a change; the caller saves them with it.</summary>
public sealed class CallRecorder(IHarbourDbContext db, TimeProvider time)
{
    private const string TimeFormat = "yyyy-MM-dd HH:mm 'UTC'";
    private const string CreatedDetails = "Requested arrival {0}.";
    private const string PlannedDetails = "Berth {0}, arrival {1}.";
    private const string ClosureDetails = "Closed from {0} to {1}: {2}";
    private const string CancelledDetails = "The call was cancelled.";

    private static readonly JsonSerializerOptions PayloadOptions =
        new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public void Created(ShipCall call) => Record(call, CallEventKind.Created, Format(CreatedDetails, Text(call.RequestedArrival)));

    public void Plan(ShipCall call, string berth, DateTimeOffset arrival)
    {
        var kind = call.Plan(berth, arrival) ? CallEventKind.Replanned : CallEventKind.Planned;
        Record(call, kind, Format(PlannedDetails, berth, Text(arrival)));
    }

    public void RequireNewPlan(ShipCall call, ClosureEntity closure)
    {
        call.RequireNewPlan();
        var details = Format(ClosureDetails, Text(closure.From), Text(closure.To), closure.Reason);
        Record(call, CallEventKind.ClosureAffected, details);
    }

    public void Cancel(ShipCall call)
    {
        call.Cancel();
        Record(call, CallEventKind.Cancelled, CancelledDetails);
    }

    private void Record(ShipCall call, CallEventKind kind, string details)
    {
        var now = time.GetUtcNow();
        db.CallEvents.Add(new CallEvent { Call = call, At = now, Kind = kind, Details = details });
        db.OutboxMessages.Add(new OutboxMessage
        {
            Type = kind.ToString(),
            Payload = JsonSerializer.Serialize(CallResponse.From(call), PayloadOptions),
            OccurredAt = now,
        });
    }

    private static string Text(DateTimeOffset at) => at.UtcDateTime.ToString(TimeFormat, CultureInfo.InvariantCulture);

    private static string Format(string template, params object[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values);
}

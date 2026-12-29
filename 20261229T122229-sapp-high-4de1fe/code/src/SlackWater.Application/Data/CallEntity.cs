using System.Text.Json.Serialization;
using SlackWater.Domain;

namespace SlackWater.Application.Data;

[JsonConverter(typeof(JsonStringEnumConverter<CallStatus>))]
public enum CallStatus
{
    Waiting,
    Planned,
    NeedsReplan,
    Cancelled,
}

public sealed class CallEntity
{
    public long Id { get; set; }

    public Guid PublicId { get; set; }

    public required string VesselName { get; set; }

    public decimal Length { get; set; }

    public decimal Draught { get; set; }

    public bool NeedsShorePower { get; set; }

    public DateTimeOffset RequestedArrival { get; set; }

    public int StayMinutes { get; set; }

    public int Priority { get; set; }

    public CallStatus Status { get; set; }

    public string? PlannedBerth { get; set; }

    public DateTimeOffset? PlannedArrival { get; set; }

    public int Revision { get; set; } = 1;

    public TimeSpan Stay => TimeSpan.FromMinutes(StayMinutes);

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, Stay);

    public void Plan(string berth, DateTimeOffset arrival)
    {
        (Status, PlannedBerth, PlannedArrival) = (CallStatus.Planned, berth, arrival);
        Revision++;
    }

    /// <summary>The planned berth and time stay on the call for reference.</summary>
    public void RequireReplan()
    {
        Status = CallStatus.NeedsReplan;
        Revision++;
    }

    public void Cancel()
    {
        (Status, PlannedBerth, PlannedArrival) = (CallStatus.Cancelled, null, null);
        Revision++;
    }
}

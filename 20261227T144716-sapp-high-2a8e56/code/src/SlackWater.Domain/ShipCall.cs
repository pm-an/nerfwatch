namespace SlackWater.Domain;

/// <summary>A ship that asks for a place. Every change raises the revision and says what kind of change it was.</summary>
public sealed class ShipCall
{
    /// <summary>The database key. Never leaves the API.</summary>
    public long Id { get; private set; }

    public required Guid PublicId { get; init; }

    public required string VesselName { get; init; }

    public required decimal Length { get; init; }

    public required decimal Draught { get; init; }

    public required bool NeedsShorePower { get; init; }

    public required DateTimeOffset RequestedArrival { get; init; }

    public required int StayMinutes { get; init; }

    public required int Priority { get; init; }

    public CallStatus Status { get; private set; } = CallStatus.Waiting;

    public string? PlannedBerth { get; private set; }

    public DateTimeOffset? PlannedArrival { get; private set; }

    public int Revision { get; private set; } = 1;

    public TimeSpan Stay => TimeSpan.FromMinutes(StayMinutes);

    public Visit ToVisit() => new(PublicId, Length, Draught, NeedsShorePower, RequestedArrival, Stay);

    public DayCall ToDayCall() => new(ToVisit(), Priority);

    /// <summary>Whether a change based on this revision may still be made.</summary>
    public bool CanChangeFrom(int revision) => Status != CallStatus.Cancelled && Revision == revision;

    public CallEventKind Plan(Slot slot)
    {
        var kind = PlannedArrival is null ? CallEventKind.Planned : CallEventKind.Replanned;
        (PlannedBerth, PlannedArrival) = (slot.BerthCode, slot.Arrival);
        ChangeTo(CallStatus.Planned);
        return kind;
    }

    /// <summary>A closure took the passage away. The old place stays visible but no longer blocks others.</summary>
    public CallEventKind LosePlace()
    {
        ChangeTo(CallStatus.NeedsReplan);
        return CallEventKind.ClosureAffected;
    }

    public CallEventKind Cancel()
    {
        ChangeTo(CallStatus.Cancelled);
        return CallEventKind.Cancelled;
    }

    private void ChangeTo(CallStatus status)
    {
        Status = status;
        Revision++;
    }
}

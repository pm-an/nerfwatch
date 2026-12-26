namespace SlackWater.Domain;

/// <summary>A call the day plan can place, with every slot it has when no other waiting call is in the way.</summary>
internal sealed class WaitingCall(DayCall call, SlotGroup[] groups)
{
    public Visit Visit { get; } = call.Visit;

    public int Priority { get; } = call.Priority;

    public SlotGroup[] Groups { get; } = groups;

    public long Requested { get; } = call.Visit.RequestedArrival.UtcTicks;

    public long Stay { get; } = call.Visit.Stay.Ticks;

    public int FirstStep { get; } = groups.Min(group => ArrivalSteps.NextSet(group.AnyBerth, 0));

    /// <summary>The cost above that of the first valid slot, in priority steps.</summary>
    public long ExtraCost(Placement placement) =>
        (long)Priority * ((placement.Exists ? placement.Step : ArrivalSteps.LeftOut) - FirstStep);
}

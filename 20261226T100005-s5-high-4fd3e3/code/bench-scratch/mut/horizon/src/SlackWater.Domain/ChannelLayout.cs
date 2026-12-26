namespace SlackWater.Domain;

/// <summary>Lays out the lanes that a set of calls needs.</summary>
internal sealed class ChannelLayout
{
    private readonly List<ChannelLane> lanes = [];
    private readonly long origin;
    private readonly int words;

    public ChannelLayout(WaitingCall[] calls)
    {
        var longestTransit = calls.Max(call => call.Groups.Max(group => group.Transit));
        origin = calls.Min(call => call.Requested) - (2 * longestTransit) - ArrivalSteps.Ticks;
        var end = calls.Max(call => call.Requested + call.Stay) + longestTransit;
        words = (ArrivalSteps.RoundUp(end - origin) >> ArrivalSteps.WordShift) + ArrivalSteps.Words + 2;
        foreach (var call in calls)
        {
            foreach (var group in call.Groups)
            {
                LaneFor(group.Transit, call.Requested - group.Transit);
                LaneFor(group.Transit, call.Requested + call.Stay);
            }
        }

        Uses = [.. calls.Select(call => call.Groups.Select(group => UseFor(call, group.Transit)).ToArray())];
        Lanes = [.. lanes.Select(lane => lane.Blocked)];
    }

    public ulong[][] Lanes { get; }

    /// <summary>By call and slot group.</summary>
    public ChannelUse[][] Uses { get; }

    private ChannelLane LaneFor(long transit, long start)
    {
        var laneOrigin = origin + ((start - origin) % ArrivalSteps.Ticks);
        var lane = lanes.Find(known => known.Transit == transit && known.Origin == laneOrigin);
        if (lane is null)
        {
            lane = new ChannelLane(transit, laneOrigin, new ulong[words]);
            lanes.Add(lane);
        }

        return lane;
    }

    private ChannelUse UseFor(WaitingCall call, long transit)
    {
        var inboundStart = call.Requested - transit;
        var outboundStart = call.Requested + call.Stay;
        var inbound = LaneFor(transit, inboundStart);
        var outbound = LaneFor(transit, outboundStart);
        var runs = lanes.SelectMany(lane => new[]
        {
            lane.RunFor(inboundStart, call.Requested),
            lane.RunFor(outboundStart, outboundStart + transit),
        });
        return new ChannelUse(
            inbound.Blocked, inbound.StepOf(inboundStart), outbound.Blocked, outbound.StepOf(outboundStart), [.. runs]);
    }
}

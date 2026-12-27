namespace SlackWater.Domain.DayPlanning;

/// <summary>Up to eight neighbouring steps at which one call may arrive at one berth.</summary>
internal readonly struct ArrivalWindow(ArrivalMode mode, int berth, int firstStep, ulong openSteps, ModeInChannel channel)
{
    public const int Steps = 8;

    // Fields, because the search reads them millions of times and a debug build calls every property.
    public readonly ArrivalMode Mode = mode;
    public readonly ModeInChannel Channel = channel;
    public readonly int Berth = berth;
    public readonly int FirstStep = firstStep;
    public readonly ulong OpenSteps = openSteps;
    public readonly int InboundBit = channel.InboundBit + firstStep;
    public readonly int OutboundBit = channel.OutboundBit + firstStep;

    /// <summary>
    /// The windows of a call, cheapest first, when channel and berth time cost a share of their price.
    /// Windows that then cost more than leaving the call out are not in the list.
    /// </summary>
    public static ArrivalWindow[] CheapestFirst(PlannableCall call, ModeInChannel[] channels, Func<int, int, int, double> priceOf)
    {
        var windows = new List<(double Cost, ArrivalWindow Window)>();
        for (var mode = 0; mode < call.Modes.Length; mode++)
        {
            for (var berth = 0; berth < call.Modes[mode].OpenSteps.Length; berth++)
            {
                for (var first = 0; first < ArrivalSteps.Count; first += Steps)
                {
                    var open = Enumerable.Range(first, Math.Min(Steps, ArrivalSteps.Count - first))
                        .Where(step => call.Modes[mode].OpenSteps[berth][step])
                        .ToArray();
                    if (open.Length == 0)
                    {
                        continue;
                    }

                    var bits = open.Aggregate(0UL, (set, step) => set | (1UL << (step - first)));
                    var cost = open.Min(step => call.CostAt(step) + priceOf(mode, berth, step));
                    windows.Add((cost, new ArrivalWindow(call.Modes[mode], berth, first, bits, channels[mode])));
                }
            }
        }

        return [.. windows.Where(entry => entry.Cost < call.LeftOutCost).OrderBy(entry => entry.Cost).Select(entry => entry.Window)];
    }
}

/// <summary>Where a visit that arrives at step 0 is in the lanes of the channel. Later arrivals are as many bits further on.</summary>
internal sealed class ModeInChannel(ArrivalMode mode, ChannelLanes lanes)
{
    public readonly int InboundBit = lanes.BitOf(mode.FirstInbound);
    public readonly int OutboundBit = lanes.BitOf(mode.FirstOutbound);
    public readonly BitRange[] Blocked = [.. lanes.BlockedBy(mode.FirstInbound), .. lanes.BlockedBy(mode.FirstOutbound)];
}

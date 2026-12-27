namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// Numbers the moments at which a transit can start, so that a set of bits can hold the ones that are blocked.
/// Starts that differ in transit length, or do not lie whole steps apart, are in different lanes.
/// </summary>
internal sealed class ChannelLanes
{
    private const int BitsPerWord = 64;

    private readonly List<(long Transit, long Remainder)> _lanes = [];
    private readonly long _origin;
    private readonly int _bitsPerLane;

    public ChannelLanes(IReadOnlyList<ArrivalMode> modes)
    {
        if (modes.Count == 0)
        {
            return;
        }

        var margin = modes.Max(mode => mode.Transit) + ArrivalSteps.TicksPerStep;
        _origin = modes.Min(mode => mode.FirstInbound.Start) - margin;
        var lastStart = modes.Max(mode => mode.FirstOutbound.End) + (ArrivalSteps.Count * ArrivalSteps.TicksPerStep) + margin;
        _bitsPerLane = (int)((lastStart - _origin) / ArrivalSteps.TicksPerStep) + BitsPerWord;
        foreach (var mode in modes)
        {
            Register(mode.FirstInbound);
            Register(mode.FirstOutbound);
        }
    }

    public int Count => _lanes.Count;

    /// <summary>The number of 64-bit words that hold every lane.</summary>
    public int Words => (_bitsPerLane * _lanes.Count / BitsPerWord) + 2;

    /// <summary>The bit for the start of a transit.</summary>
    public int BitOf(Period transit)
    {
        var lane = _lanes.IndexOf(LaneOf(transit));
        return (lane * _bitsPerLane) + (int)((transit.Start - _origin) / ArrivalSteps.TicksPerStep);
    }

    /// <summary>For each lane the first and last start that overlaps a transit.</summary>
    public IEnumerable<BitRange> BlockedBy(Period transit)
    {
        for (var lane = 0; lane < _lanes.Count; lane++)
        {
            var (length, remainder) = _lanes[lane];
            if (length == 0 || transit.Start == transit.End)
            {
                continue;
            }

            var laneStart = _origin + remainder;
            var first = ((transit.Start - length - laneStart) / ArrivalSteps.TicksPerStep) + 1;
            var last = (transit.End - 1 - laneStart) / ArrivalSteps.TicksPerStep;
            yield return new BitRange((lane * _bitsPerLane) + (int)first, (lane * _bitsPerLane) + (int)last);
        }
    }

    private void Register(Period transit)
    {
        var lane = LaneOf(transit);
        if (!_lanes.Contains(lane))
        {
            _lanes.Add(lane);
        }
    }

    private (long Transit, long Remainder) LaneOf(Period transit) =>
        (transit.End - transit.Start, (transit.Start - _origin) % ArrivalSteps.TicksPerStep);
}

/// <summary>Neighbouring bits, both ends included.</summary>
internal readonly record struct BitRange(int First, int Last);

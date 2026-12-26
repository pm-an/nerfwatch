using System.Numerics;

namespace SlackWater.Domain;

/// <summary>
/// One plan under construction. Costs count priority times steps instead of minutes.
/// Plain arrays and loops: the search has to be fast in a Debug build too.
/// </summary>
internal sealed class DaySchedule
{
    public const int LeftOutSteps = LeftOutMinutes / DayOpenings.StepMinutes;
    private const int LeftOutMinutes = 4320;
    private const int Words = DayOpenings.WordCount;

    // What a pass over all calls costs besides the calls, so that few calls do not mean many more passes.
    private const int WorkPerPass = 40;

    private readonly int _versionCount;
    private readonly ulong[] _open;
    private readonly ulong[] _channel;
    private readonly ulong[] _berth;
    private readonly int[] _versionStarts;
    private readonly int[] _priorities;
    private readonly int[] _requestedSteps;
    private readonly int[] _steps;
    private readonly int[] _berths;
    private readonly int[] _versions;
    private readonly ulong[] _taken;

    public DaySchedule(DayOpenings openings, DaySeparations separations)
    {
        CallCount = openings.Calls.Count;
        BerthCount = openings.Berths.Count;
        _versionCount = separations.VersionCount;
        _open = openings.Bits;
        _channel = separations.Channel;
        _berth = separations.Berth;
        _versionStarts = separations.VersionStarts;
        _priorities = [.. openings.Calls.Select(call => call.Priority)];
        var earliest = openings.Calls.Min(call => call.Visit.RequestedArrival);
        _requestedSteps = [.. openings.Calls.Select(call => (int)((call.Visit.RequestedArrival - earliest) / DayOpenings.Step))];
        _steps = new int[CallCount];
        _berths = new int[CallCount];
        _versions = new int[CallCount];
        _taken = new ulong[BerthCount];
        Clear();
    }

    public int CallCount { get; }

    public int BerthCount { get; }

    public int Cost { get; private set; }

    /// <summary>Grows with the time spent, but is the same on every machine.</summary>
    public long Work { get; private set; }

    public void Clear()
    {
        Array.Fill(_steps, DayPlacement.LeftOut.Step);
        Cost = _priorities.Sum() * LeftOutSteps;
    }

    public int Priority(int call) => _priorities[call];

    public bool IsPlanned(int call) => _steps[call] >= 0;

    public DayPlacement At(int call) => _steps[call] < 0 ? DayPlacement.LeftOut : new DayPlacement(_berths[call], _steps[call]);

    /// <summary>What planning the call saves compared with leaving it out.</summary>
    public int Saving(int call) => _steps[call] < 0 ? 0 : _priorities[call] * (LeftOutSteps - _steps[call]);

    /// <summary>The arrival on an axis shared by all calls; the requested arrival for a call that is left out.</summary>
    public int ArrivalStep(int call) => _requestedSteps[call] + Math.Max(_steps[call], 0);

    public void Place(int call, DayPlacement placement)
    {
        var starts = call * (_versionCount + 1);
        var version = 0;
        while (_versionStarts[starts + version + 1] <= placement.Step)
        {
            version++;
        }

        _steps[call] = placement.Step;
        _berths[call] = placement.Berth;
        _versions[call] = version;
        Cost -= Saving(call);
    }

    public void Remove(int call)
    {
        Cost += Saving(call);
        _steps[call] = DayPlacement.LeftOut.Step;
    }

    /// <summary>Collects the planned calls that break a traffic rule together with this one and returns how many there are.</summary>
    public int FindConflicts(int call, int[] conflicts)
    {
        var (steps, versions, berths) = (_steps, _versions, _berths);
        var (ownBit, ownBerth) = (steps[call] + DaySeparations.ZeroBit, berths[call]);
        var row = ((call * _versionCount) + versions[call]) * steps.Length * _versionCount;
        var count = 0;
        for (var other = 0; other < steps.Length; other++)
        {
            var step = steps[other];
            if (step < 0 || other == call)
            {
                continue;
            }

            var bit = ownBit - step;
            var word = ((row + (other * _versionCount) + versions[other]) * DaySeparations.EntrySize) + (bit >> 6);
            var differences = berths[other] == ownBerth ? _channel[word] | _berth[word] : _channel[word];
            if ((differences >> (bit & 63) & 1) != 0)
            {
                conflicts[count++] = other;
            }
        }

        Work += WorkPerPass + steps.Length;
        return count;
    }

    /// <summary>The first step from the given one that is open when no other waiting call is planned.</summary>
    public DayPlacement NextOpen(int call, int berth, int step)
    {
        var row = ((call * BerthCount) + berth) * Words;
        var word = step / DayOpenings.WordBits;
        var open = _open[row + word] & (ulong.MaxValue << (step % DayOpenings.WordBits));
        while (open == 0 && ++word < Words)
        {
            open = _open[row + word];
        }

        return open == 0
            ? DayPlacement.LeftOut
            : new DayPlacement(berth, (word * DayOpenings.WordBits) + BitOperations.TrailingZeroCount(open));
    }

    /// <summary>The earliest placement up to the given step that fits between the planned calls.</summary>
    public DayPlacement FirstFree(int call, int lastStep)
    {
        var starts = call * (_versionCount + 1);
        for (var version = 0; version < _versionCount; version++)
        {
            var first = _versionStarts[starts + version];
            var last = Math.Min(_versionStarts[starts + version + 1] - 1, lastStep);
            for (var word = first >> 6; first <= last && word <= last >> 6; word++)
            {
                var inRange = (word == first >> 6 ? ulong.MaxValue << (first & 63) : ulong.MaxValue)
                    & (word == last >> 6 ? ulong.MaxValue >> (63 - (last & 63)) : ulong.MaxValue);
                var placement = FirstFreeInWord(call, version, word, inRange);
                if (placement.IsPlanned)
                {
                    return placement;
                }
            }
        }

        return DayPlacement.LeftOut;
    }

    private DayPlacement FirstFreeInWord(int call, int version, int word, ulong inRange)
    {
        var openRow = (call * BerthCount * Words) + word;
        var open = 0UL;
        for (var berth = 0; berth < BerthCount; berth++)
        {
            open |= _open[openRow + (berth * Words)];
        }

        var channelFree = MarkTaken((call * _versionCount) + version, (word * DayOpenings.WordBits) + DaySeparations.ZeroBit, open & inRange);
        if (channelFree == 0)
        {
            return DayPlacement.LeftOut;
        }

        var (bestBit, bestBerth) = (DayOpenings.WordBits, 0);
        for (var berth = 0; berth < BerthCount; berth++)
        {
            var bit = BitOperations.TrailingZeroCount(_open[openRow + (berth * Words)] & channelFree & ~_taken[berth]);
            if (bit < bestBit)
            {
                (bestBit, bestBerth) = (bit, berth);
            }
        }

        return bestBit == DayOpenings.WordBits
            ? DayPlacement.LeftOut
            : new DayPlacement(bestBerth, (word * DayOpenings.WordBits) + bestBit);
    }

    /// <summary>Marks the steps at which each berth is taken and returns those of the given steps at which the channel is free.</summary>
    private ulong MarkTaken(int visit, int firstBit, ulong channelFree)
    {
        var (steps, versions, channel, berth, taken) = (_steps, _versions, _channel, _berth, _taken);
        Array.Clear(taken);
        var row = visit * steps.Length * _versionCount;
        var other = 0;
        for (; other < steps.Length && channelFree != 0; other++)
        {
            var step = steps[other];
            if (step < 0)
            {
                continue;
            }

            var bit = firstBit - step;
            var word = ((row + (other * _versionCount) + versions[other]) * DaySeparations.EntrySize) + (bit >> 6);
            var shift = bit & 63;
            channelFree &= ~((channel[word] >> shift) | (channel[word + 1] << 1 << (63 - shift)));
            taken[_berths[other]] |= (berth[word] >> shift) | (berth[word + 1] << 1 << (63 - shift));
        }

        Work += WorkPerPass + other;
        return channelFree;
    }
}

using System.Numerics;

namespace SlackWater.Domain.DayPlanning;

/// <summary>A valid plan that the search changes call by call.</summary>
internal sealed class DayPlanDraft
{
    private const int NotPlanned = -1;

    private readonly PlannableCall[] _calls;
    private readonly int[] _steps;
    private readonly int[] _berths;
    private readonly long[] _starts;
    private readonly long[] _ends;
    private readonly long[] _turnarounds;
    private readonly ModeInChannel[] _channels;
    private readonly ulong[] _blockedStarts;

    // The planned calls of each berth in order of time, in one array with a row for every berth.
    private readonly int[] _rows;
    private readonly int[] _rowLengths;

    public DayPlanDraft(DayPlanProblem problem)
    {
        _calls = problem.Calls;
        _steps = [.. Enumerable.Repeat(NotPlanned, _calls.Length)];
        _berths = new int[_calls.Length];
        _starts = new long[_calls.Length];
        _ends = new long[_calls.Length];
        _turnarounds = new long[_calls.Length];
        _channels = new ModeInChannel[_calls.Length];
        _blockedStarts = new ulong[problem.Lanes.Words];
        _rows = new int[_calls.Length * problem.Berths.Length];
        _rowLengths = new int[problem.Berths.Length];
        Cost = _calls.Sum(call => call.LeftOutCost);
    }

    public long Cost { get; private set; }

    /// <summary>How many windows <see cref="TryPlan"/> has looked at, as a measure of the time spent.</summary>
    public long WindowsTried { get; private set; }

    public bool IsPlanned(int call) => _steps[call] != NotPlanned;

    public int BerthOf(int call) => _berths[call];

    public long ArrivalOf(int call) => _starts[call];

    public long DepartureOf(int call) => _ends[call];

    /// <summary>The time between a moment and the nearest border of a planned stay.</summary>
    public long DistanceTo(long moment, int call) =>
        Math.Min(Math.Abs(_starts[call] - moment), Math.Abs(_ends[call] - moment));

    public void CopyFrom(DayPlanDraft other)
    {
        Array.Copy(other._steps, _steps, _steps.Length);
        Array.Copy(other._berths, _berths, _berths.Length);
        Array.Copy(other._starts, _starts, _starts.Length);
        Array.Copy(other._ends, _ends, _ends.Length);
        Array.Copy(other._turnarounds, _turnarounds, _turnarounds.Length);
        Array.Copy(other._channels, _channels, _channels.Length);
        Array.Copy(other._blockedStarts, _blockedStarts, _blockedStarts.Length);
        Array.Copy(other._rows, _rows, _rows.Length);
        Array.Copy(other._rowLengths, _rowLengths, _rowLengths.Length);
        Cost = other.Cost;
    }

    public void Remove(ReadOnlySpan<int> calls)
    {
        foreach (var call in calls)
        {
            if (IsPlanned(call))
            {
                Remove(call);
            }
        }

        // Neighbouring transits block some of the same starts, so the bits of one call cannot simply be cleared.
        Array.Clear(_blockedStarts);
        for (var call = 0; call < _steps.Length; call++)
        {
            if (_steps[call] != NotPlanned)
            {
                BlockChannel(_channels[call], _steps[call]);
            }
        }
    }

    /// <summary>
    /// Plans a call at the first free step of the first window that has room. Now and then it passes free steps over:
    /// two ships that each keep the other from coming earlier are only found that way.
    /// </summary>
    public void TryPlan(int call, ArrivalWindow[] windows, Random random, double skipChance)
    {
        var tried = 0;
        while (tried < windows.Length)
        {
            ref readonly var window = ref windows[tried++];
            var free = window.OpenSteps & ~(BlockedFrom(window.InboundBit) | BlockedFrom(window.OutboundBit));
            if (free != 0 && random.NextDouble() < skipChance)
            {
                free &= ulong.MaxValue << random.Next(1, ArrivalWindow.Steps + 1);
            }

            if (free == 0)
            {
                continue;
            }

            var offset = FirstOffsetWithFreeBerth(in window, free);
            if (offset != ArrivalWindow.Steps)
            {
                Plan(call, in window, window.FirstStep + offset);
                break;
            }
        }

        WindowsTried += tried;
    }

    private void Remove(int call)
    {
        var row = _berths[call] * _calls.Length;
        var length = --_rowLengths[_berths[call]];
        var index = Array.IndexOf(_rows, call, row, length + 1);
        Array.Copy(_rows, index + 1, _rows, index, row + length - index);
        Cost += _calls[call].LeftOutCost - _calls[call].CostAt(_steps[call]);
        _steps[call] = NotPlanned;
    }

    private void Plan(int call, in ArrivalWindow window, int step)
    {
        var mode = window.Mode;
        var start = mode.Requested + (step * ArrivalSteps.TicksPerStep);
        _steps[call] = step;
        _berths[call] = window.Berth;
        _starts[call] = start;
        _ends[call] = start + mode.Stay;
        _turnarounds[call] = mode.Turnaround;
        _channels[call] = window.Channel;
        BlockChannel(window.Channel, step);
        Cost += _calls[call].CostAt(step) - _calls[call].LeftOutCost;

        var row = window.Berth * _calls.Length;
        var index = row + _rowLengths[window.Berth]++;
        while (index > row && _starts[_rows[index - 1]] > start)
        {
            _rows[index] = _rows[index - 1];
            index--;
        }

        _rows[index] = call;
    }

    /// <summary>The first free step of a window at which the berth is free too, or the window size when there is none.</summary>
    private int FirstOffsetWithFreeBerth(in ArrivalWindow window, ulong free)
    {
        var mode = window.Mode;
        var windowStart = mode.Requested + (window.FirstStep * ArrivalSteps.TicksPerStep);
        var row = window.Berth * _calls.Length;
        var rowEnd = row + _rowLengths[window.Berth];
        var offset = BitOperations.TrailingZeroCount(free);
        for (var i = row; i < rowEnd; i++)
        {
            var other = _rows[i];
            var turnaround = Math.Max(mode.Turnaround, _turnarounds[other]);
            var arrival = windowStart + (offset * ArrivalSteps.TicksPerStep);
            if (arrival + mode.Stay + turnaround <= _starts[other])
            {
                break;
            }

            var berthFree = _ends[other] + turnaround;
            if (arrival >= berthFree)
            {
                continue;
            }

            var wait = (berthFree - windowStart + ArrivalSteps.TicksPerStep - 1) / ArrivalSteps.TicksPerStep;
            free = wait < ArrivalWindow.Steps ? free & (ulong.MaxValue << (int)wait) : 0;
            if (free == 0)
            {
                return ArrivalWindow.Steps;
            }

            offset = BitOperations.TrailingZeroCount(free);
        }

        return offset;
    }

    private ulong BlockedFrom(int bit)
    {
        var word = bit >> 6;
        var shift = bit & 63;
        var bits = _blockedStarts[word] >> shift;
        return shift == 0 ? bits : bits | (_blockedStarts[word + 1] << (64 - shift));
    }

    private void BlockChannel(ModeInChannel channel, int step)
    {
        var ranges = channel.Blocked;
        for (var i = 0; i < ranges.Length; i++)
        {
            var first = ranges[i].First + step;
            var last = ranges[i].Last + step;
            var word = first >> 6;
            var lastWord = last >> 6;
            var mask = ulong.MaxValue << (first & 63);
            while (word < lastWord)
            {
                _blockedStarts[word++] |= mask;
                mask = ulong.MaxValue;
            }

            _blockedStarts[word] |= mask & (ulong.MaxValue >> (63 - (last & 63)));
        }
    }
}

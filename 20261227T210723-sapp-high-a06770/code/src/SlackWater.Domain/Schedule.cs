using System.Numerics;

namespace SlackWater.Domain;

/// <summary>Stays of a day plan that is being built. Every stay in it respects all the others.</summary>
internal sealed class Schedule
{
    private readonly DayJob[] _jobs;
    private readonly int _berths;
    private readonly ulong[] _channel = new ulong[DayJob.Words];
    private readonly ulong[] _berthFree;
    private readonly long[] _starts;
    private readonly long[] _ends;
    private readonly long[] _transits;
    private readonly long[] _turnarounds;

    public Schedule(DayJob[] jobs, int berths)
    {
        _jobs = jobs;
        _berths = berths;
        _berthFree = new ulong[berths * DayJob.Words];
        _starts = new long[jobs.Length];
        _ends = new long[jobs.Length];
        _transits = new long[jobs.Length];
        _turnarounds = new long[jobs.Length];
        Berth = new int[jobs.Length];
        Step = new int[jobs.Length];
        Array.Fill(Berth, -1);
    }

    /// <summary>The berth of each job, or -1 while it has no stay.</summary>
    public int[] Berth { get; }

    public int[] Step { get; }

    /// <summary>A measure of the time spent, which stands in for a clock.</summary>
    public long Work { get; private set; }

    public long CostOf(int job) =>
        _jobs[job].Call.Priority * (long)(Berth[job] < 0 ? DayPlanCost.LeftOutMinutes : (_jobs[job].ArrivalAt(Step[job]) - _jobs[job].Requested) / TimeSpan.TicksPerMinute);

    public long Cost()
    {
        var cost = 0L;
        for (var job = 0; job < _jobs.Length; job++)
        {
            cost += CostOf(job);
        }

        return cost;
    }

    public void Place(int job, int berth, int step)
    {
        var data = _jobs[job];
        var arrival = data.ArrivalAt(step);
        Berth[job] = berth;
        Step[job] = step;
        _starts[job] = arrival;
        _ends[job] = arrival + data.Stay;
        foreach (var segment in data.Segments)
        {
            if (step >= segment.First && step <= segment.Last)
            {
                (_transits[job], _turnarounds[job]) = (segment.Transit, segment.Turnaround);
            }
        }
    }

    public void Remove(int job) => Berth[job] = -1;

    public void CopyTo(Schedule other)
    {
        Array.Copy(Berth, other.Berth, Berth.Length);
        Array.Copy(Step, other.Step, Step.Length);
        Array.Copy(_starts, other._starts, _starts.Length);
        Array.Copy(_ends, other._ends, _ends.Length);
        Array.Copy(_transits, other._transits, _transits.Length);
        Array.Copy(_turnarounds, other._turnarounds, _turnarounds.Length);
    }

    public bool Conflicts(int job, int berth, int step, int other)
    {
        Reset();
        Block(_jobs[job], other);
        var word = step / 64;
        return (_channel[word] & _berthFree[(berth * DayJob.Words) + word] & (1UL << (step % 64))) == 0;
    }

    /// <summary>
    /// Places the job at its earliest free step. Berths are tried from <paramref name="firstBerth"/> on,
    /// and the first one with that step keeps it. <paramref name="skipped"/> names a berth to pass over.
    /// </summary>
    public void Insert(int job, int firstBerth, int skipped)
    {
        Reset();
        var data = _jobs[job];
        var placed = Berth;
        for (var other = 0; other < placed.Length; other++)
        {
            if (placed[other] >= 0)
            {
                Block(data, other);
            }
        }

        var open = data.Open;
        var (bestBerth, bestStep) = (-1, int.MaxValue);
        for (var turn = 0; turn < _berths; turn++)
        {
            var berth = (firstBerth + turn) % _berths;
            var step = berth == skipped ? int.MaxValue : FirstFree(open, berth, bestStep);
            if (step < bestStep)
            {
                (bestBerth, bestStep) = (berth, step);
            }
        }

        Work += 8;
        if (bestBerth >= 0)
        {
            Place(job, bestBerth, bestStep);
        }
    }

    private int FirstFree(ulong[] open, int berth, int before)
    {
        var offset = berth * DayJob.Words;
        for (var word = 0; word < DayJob.Words && word * 64 < before; word++)
        {
            var bits = open[offset + word] & _channel[word] & _berthFree[offset + word];
            if (bits != 0)
            {
                return (word * 64) + BitOperations.TrailingZeroCount(bits);
            }
        }

        return int.MaxValue;
    }

    private void Reset()
    {
        Array.Fill(_channel, ulong.MaxValue);
        Array.Fill(_berthFree, ulong.MaxValue);
    }

    /// <summary>Takes away every step at which the job would clash with the stay of the other one.</summary>
    // Written flat: a Debug build inlines nothing, and this is where the search spends its time.
    private void Block(DayJob data, int other)
    {
        Work += data.Segments.Length;
        long start = _starts[other], end = _ends[other], transit = _transits[other], turnaround = _turnarounds[other];
        var margin = transit + turnaround;
        if (start - margin >= data.ReachEnd || end + margin <= data.ReachStart)
        {
            return;
        }

        // Ticks from here on count from the requested arrival of the job.
        start -= data.Requested;
        end -= data.Requested;
        var stay = data.Stay;
        var offset = Berth[other] * DayJob.Words;
        foreach (var mine in data.Segments)
        {
            int first = mine.First, last = mine.Last;
            var own = mine.Transit;

            // Each transit of the other one meets the inbound transit, which ends at the arrival,
            // or the outbound one, which starts when the stay ends.
            Clear(_channel, 0, first, last, start - transit, start + own);
            Clear(_channel, 0, first, last, start - transit - stay - own, start - stay);
            Clear(_channel, 0, first, last, end, end + transit + own);
            Clear(_channel, 0, first, last, end - stay - own, end + transit - stay);
            var gap = mine.Turnaround > turnaround ? mine.Turnaround : turnaround;
            Clear(_berthFree, offset, first, last, start - stay - gap, end + gap);
        }
    }

    /// <summary>Clears the steps from first to last whose arrival lies strictly between the two ticks.</summary>
    private static void Clear(ulong[] mask, int offset, int first, int last, long after, long before)
    {
        if (before <= first * SuggestionWindow.StepTicks || after >= last * SuggestionWindow.StepTicks)
        {
            return;
        }

        if (after >= first * SuggestionWindow.StepTicks)
        {
            first = (int)(after / SuggestionWindow.StepTicks) + 1;
        }

        if (before <= last * SuggestionWindow.StepTicks)
        {
            last = (int)((before - 1) / SuggestionWindow.StepTicks);
        }

        if (first > last)
        {
            return;
        }

        var head = ulong.MaxValue << (first % 64);
        var tail = ulong.MaxValue >> (63 - (last % 64));
        var (from, to) = (offset + (first / 64), offset + (last / 64));
        if (from == to)
        {
            mask[from] &= ~(head & tail);
            return;
        }

        mask[from] &= ~head;
        for (var word = from + 1; word < to; word++)
        {
            mask[word] = 0;
        }

        mask[to] &= ~tail;
    }
}

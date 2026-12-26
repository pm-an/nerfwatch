using System.Numerics;

namespace SlackWater.Domain;

/// <summary>The slots of the waiting calls, and the search for the next free one.</summary>
internal sealed class DaySchedule
{
    private const double SkipChance = 0.02;
    private const int LongestSkip = 12;
    private const int RebuildEffortPerCall = 4;

    private readonly WaitingCall[] calls;
    private readonly ulong[][] lanes;
    private readonly ChannelUse[][] uses;
    private readonly Placement[] placements;
    private readonly long[] arrivals;
    private readonly long[] departures;
    private readonly long[] turnarounds;
    private readonly int[][] berthCalls;
    private readonly int[] berthCounts;

    public DaySchedule(WaitingCall[] calls, int berths)
    {
        this.calls = calls;
        var layout = new ChannelLayout(calls);
        lanes = layout.Lanes;
        uses = layout.Uses;
        placements = new Placement[calls.Length];
        Array.Fill(placements, Placement.None);
        arrivals = new long[calls.Length];
        departures = new long[calls.Length];
        turnarounds = new long[calls.Length];
        berthCalls = [.. Enumerable.Range(0, berths).Select(_ => new int[calls.Length])];
        berthCounts = new int[berths];
    }

    /// <summary>A measure of the work done so far that, unlike time, is the same in every run.</summary>
    public long Effort { get; private set; }

    public Placement PlacementOf(int call) => placements[call];

    public long ArrivalOf(int call) => arrivals[call];

    public void Place(int call, Placement placement)
    {
        var group = calls[call].Groups[placement.Group];
        var berth = group.Berths[placement.Berth];
        placements[call] = placement;
        arrivals[call] = calls[call].Requested + (placement.Step * ArrivalSteps.Ticks);
        departures[call] = arrivals[call] + calls[call].Stay;
        turnarounds[call] = group.Turnaround;
        berthCalls[berth][berthCounts[berth]++] = call;
    }

    public void Remove(int call)
    {
        var placement = placements[call];
        if (!placement.Exists)
        {
            return;
        }

        var berth = calls[call].Groups[placement.Group].Berths[placement.Berth];
        var stays = berthCalls[berth];
        stays[Array.IndexOf(stays, call)] = stays[--berthCounts[berth]];
        placements[call] = Placement.None;
    }

    /// <summary>Copies the calls alongside at some moment of the period and returns how many there are.</summary>
    public int CopyCallsBetween(long from, long to, int[] target)
    {
        var count = 0;
        for (var call = 0; call < placements.Length; call++)
        {
            if (arrivals[call] < to && departures[call] > from && placements[call].Exists)
            {
                target[count++] = call;
            }
        }

        return count;
    }

    /// <summary>Copies the calls that cannot stay when the given call takes a slot and returns how many there are.</summary>
    public int CopyConflicts(int call, Placement placement, int[] target)
    {
        var group = calls[call].Groups[placement.Group];
        var berth = group.Berths[placement.Berth];
        var arrival = calls[call].Requested + (placement.Step * ArrivalSteps.Ticks);
        var departure = arrival + calls[call].Stay;
        var count = 0;
        for (var other = 0; other < placements.Length; other++)
        {
            if (other == call || !placements[other].Exists)
            {
                continue;
            }

            var otherGroup = calls[other].Groups[placements[other].Group];
            if (TransitsOverlap(arrival, departure, group.Transit, arrivals[other], departures[other], otherGroup.Transit)
                || (otherGroup.Berths[placements[other].Berth] == berth && StaysOverlap(arrival, departure, group.Turnaround, other)))
            {
                target[count++] = other;
            }
        }

        return count;
    }

    public void RebuildChannel()
    {
        foreach (var lane in lanes)
        {
            Array.Clear(lane);
        }

        Effort += RebuildEffortPerCall * placements.Length;
        for (var call = 0; call < placements.Length; call++)
        {
            if (placements[call].Exists)
            {
                BlockChannel(call);
            }
        }
    }

    public void BlockChannel(int call)
    {
        var placement = placements[call];
        var runs = uses[call][placement.Group].Runs;
        Effort += runs.Length;
        foreach (var run in runs)
        {
            var blocked = run.Blocked;
            var first = run.First + placement.Step;
            for (var length = run.Length; length > 0; length -= ArrivalSteps.WordBits)
            {
                var mask = length < ArrivalSteps.WordBits ? (1UL << length) - 1 : ulong.MaxValue;
                var word = first >> ArrivalSteps.WordShift;
                blocked[word] |= mask << first;
                blocked[word + 1] |= mask >> 1 >> (ArrivalSteps.BitMask - (first & ArrivalSteps.BitMask));
                first += ArrivalSteps.WordBits;
            }
        }
    }

    /// <summary>
    /// The first free slot before the limit. The random source picks among berths that are free at the same step and now and
    /// then passes over a slot, because the first free slot is not always the best one for the harbour.
    /// </summary>
    public Placement FirstFree(int call, int limit, Random random)
    {
        var groups = calls[call].Groups;
        var best = Placement.None;
        for (var word = calls[call].FirstStep >> ArrivalSteps.WordShift; word << ArrivalSteps.WordShift < limit; word++)
        {
            for (var index = 0; index < groups.Length; index++)
            {
                var free = groups[index].AnyBerth[word];
                Effort++;
                if (free != 0)
                {
                    free &= ~BlockedArrivals(uses[call][index], word << ArrivalSteps.WordShift);
                }

                if (free != 0)
                {
                    best = FirstFreeInWord(call, index, word, free, best, ref limit, random);
                }
            }

            if (best.Exists)
            {
                return best;
            }
        }

        return best;
    }

    private Placement FirstFreeInWord(int call, int groupIndex, int word, ulong channelFree, Placement best, ref int limit, Random random)
    {
        var group = calls[call].Groups[groupIndex];
        var berths = group.Berths;
        var start = word << ArrivalSteps.WordShift;
        var berth = random.Next(berths.Count);
        for (var remaining = berths.Count; remaining > 0; remaining--)
        {
            berth = berth == 0 ? berths.Count - 1 : berth - 1;
            var free = group.Steps[berth][word] & channelFree;
            while (free != 0)
            {
                var step = start + BitOperations.TrailingZeroCount(free);
                if (step >= limit)
                {
                    break;
                }

                var next = BerthFreeFrom(call, group.Turnaround, berths[berth], step);
                if (next == step)
                {
                    if (random.NextDouble() >= SkipChance)
                    {
                        best = new Placement(step, groupIndex, berth);
                        limit = step;
                        break;
                    }

                    next = step + 1 + random.Next(LongestSkip);
                }

                free = next - start < ArrivalSteps.WordBits ? free & (ulong.MaxValue << next) : 0;
            }
        }

        return best;
    }

    /// <summary>The step itself when the berth is free, otherwise the first step after the stay that is in the way.</summary>
    private int BerthFreeFrom(int call, long turnaround, int berth, int step)
    {
        var requested = calls[call].Requested;
        var arrival = requested + (step * ArrivalSteps.Ticks);
        var departure = arrival + calls[call].Stay;
        var stays = berthCalls[berth];
        var count = berthCounts[berth];
        Effort += count;
        for (var index = 0; index < count; index++)
        {
            var other = stays[index];
            if (StaysOverlap(arrival, departure, turnaround, other))
            {
                return ArrivalSteps.RoundUp(departures[other] + Math.Max(turnaround, turnarounds[other]) - requested);
            }
        }

        return step;
    }

    /// <summary>Both ships keep their own turnaround time, so the longer one decides.</summary>
    private bool StaysOverlap(long arrival, long departure, long turnaround, int other)
    {
        var gap = turnarounds[other] > turnaround ? turnarounds[other] : turnaround;
        return arrivals[other] < departure + gap && arrival < departures[other] + gap;
    }

    private static bool TransitsOverlap(long arrival, long departure, long transit, long otherArrival, long otherDeparture, long otherTransit) =>
        (arrival - transit < otherArrival && otherArrival - otherTransit < arrival)
        || (arrival - transit < otherDeparture + otherTransit && otherDeparture < arrival)
        || (departure < otherArrival && otherArrival - otherTransit < departure + transit)
        || (departure < otherDeparture + otherTransit && otherDeparture < departure + transit);

    private static ulong BlockedArrivals(ChannelUse use, int step) =>
        Read(use.Inbound, use.InboundStart + step) | Read(use.Outbound, use.OutboundStart + step);

    private static ulong Read(ulong[] lane, int start)
    {
        var word = start >> ArrivalSteps.WordShift;
        return (lane[word] >> start) | (lane[word + 1] << 1 << (ArrivalSteps.BitMask - (start & ArrivalSteps.BitMask)));
    }
}

using System.Numerics;

namespace SlackWater.Domain.Planning;

/// <summary>The added stays of one day plan in the making.</summary>
internal sealed class Timetable
{
    public const int Unplaced = -1;

    private readonly CandidateCall[] calls;
    private readonly ulong[] channel = new ulong[CandidateCall.Words];
    private readonly ulong[][] berths;
    private readonly int[] berth;
    private readonly int[] step;
    private readonly long[] arrival;
    private readonly RulesSegment?[] rules;

    public Timetable(CandidateCall[] calls, int berthCount)
    {
        this.calls = calls;
        berths = [.. Enumerable.Range(0, berthCount).Select(_ => new ulong[CandidateCall.Words])];
        berth = new int[calls.Length];
        step = new int[calls.Length];
        arrival = new long[calls.Length];
        rules = new RulesSegment?[calls.Length];
        Array.Fill(berth, Unplaced);
        Cost = calls.Sum(call => LeftOutCost(call));
    }

    public long Cost { get; private set; }

    public int PlacedCount { get; private set; }

    public int BerthOf(int call) => berth[call];

    public int StepOf(int call) => step[call];

    public long ArrivalOf(int call) => berth[call] == Unplaced ? calls[call].Requested : arrival[call];

    public void CopyFrom(Timetable other)
    {
        other.berth.CopyTo(berth, 0);
        other.step.CopyTo(step, 0);
        other.arrival.CopyTo(arrival, 0);
        other.rules.CopyTo(rules, 0);
        Cost = other.Cost;
        PlacedCount = other.PlacedCount;
    }

    public void Remove(int call)
    {
        if (berth[call] == Unplaced)
        {
            return;
        }

        Cost += LeftOutCost(calls[call]) - WaitingCost(calls[call], step[call]);
        berth[call] = Unplaced;
        PlacedCount--;
    }

    /// <summary>Puts the call at its earliest free slot, if it has one.</summary>
    public void Insert(int call, Random random)
    {
        var candidate = calls[call];
        BlockTakenSteps(candidate);
        var (chosenBerth, chosenStep) = EarliestSlot(candidate, random);
        if (chosenBerth == Unplaced)
        {
            return;
        }

        berth[call] = chosenBerth;
        step[call] = chosenStep;
        arrival[call] = candidate.Requested + (chosenStep * ArrivalGrid.StepTicks);
        rules[call] = Array.Find(candidate.Segments, segment => chosenStep <= segment.Last);
        Cost += WaitingCost(candidate, chosenStep) - LeftOutCost(candidate);
        PlacedCount++;
    }

    private static long WaitingCost(CandidateCall call, int atStep) =>
        (long)call.Priority * atStep * ArrivalGrid.StepMinutes;

    private static long LeftOutCost(CandidateCall call) => (long)call.Priority * DayPlanCost.LeftOutMinutes;

    /// <summary>The earliest slot over all berths; berths that tie are chosen at random.</summary>
    private (int Berth, int Step) EarliestSlot(CandidateCall call, Random random)
    {
        var chosenBerth = Unplaced;
        var chosenStep = ArrivalGrid.Count;
        var ties = 0;
        for (var index = 0; index < berths.Length; index++)
        {
            var open = call.Open[index];
            if (open is null)
            {
                continue;
            }

            var found = FirstFree(open, berths[index]);
            if (found < chosenStep)
            {
                (chosenBerth, chosenStep, ties) = (index, found, 1);
            }
            else if (found == chosenStep && found < ArrivalGrid.Count && random.Next(++ties) == 0)
            {
                chosenBerth = index;
            }
        }

        return (chosenBerth, chosenStep);
    }

    private int FirstFree(ulong[] open, ulong[] taken)
    {
        for (var word = 0; word < CandidateCall.Words; word++)
        {
            var free = open[word] & ~channel[word] & ~taken[word];
            if (free != 0)
            {
                return (word * 64) + BitOperations.TrailingZeroCount(free);
            }
        }

        return ArrivalGrid.Count;
    }

    private void BlockTakenSteps(CandidateCall call)
    {
        Array.Clear(channel);
        foreach (var taken in berths)
        {
            Array.Clear(taken);
        }

        for (var other = 0; other < calls.Length; other++)
        {
            if (berth[other] == Unplaced)
            {
                continue;
            }

            foreach (var segment in call.Segments)
            {
                BlockChannel(call, segment, other);
                BlockBerth(call, segment, other);
            }
        }
    }

    /// <summary>Both transits of the call must stay clear of both transits of the other stay.</summary>
    private void BlockChannel(CandidateCall call, RulesSegment segment, int other)
    {
        var otherTransit = rules[other]!.Transit;
        var inbound = arrival[other] - otherTransit;
        var outbound = arrival[other] + calls[other].Stay;
        var both = otherTransit + segment.Transit;

        // Arrivals whose inbound transit, then whose outbound transit, would meet one of the other's.
        Block(channel, call, segment, inbound, inbound + both);
        Block(channel, call, segment, outbound, outbound + both);
        var leaving = call.Stay + segment.Transit;
        Block(channel, call, segment, inbound - leaving, inbound - leaving + both);
        Block(channel, call, segment, outbound - leaving, outbound - leaving + both);
    }

    private void BlockBerth(CandidateCall call, RulesSegment segment, int other)
    {
        // Each of two added stays is checked with its own rules, so the longer turnaround counts.
        var turnaround = Math.Max(segment.Turnaround, rules[other]!.Turnaround);
        var from = arrival[other] - turnaround - call.Stay;
        var to = arrival[other] + calls[other].Stay + turnaround;
        Block(berths[berth[other]], call, segment, from, to);
    }

    /// <summary>Marks the steps of the segment whose arrival lies strictly between the two moments.</summary>
    private static void Block(ulong[] taken, CandidateCall call, RulesSegment segment, long after, long before)
    {
        var afterRequest = after - call.Requested;
        var beforeRequest = before - call.Requested - 1;
        if (beforeRequest < 0)
        {
            return;
        }

        var first = afterRequest < 0 ? 0 : (afterRequest / ArrivalGrid.StepTicks) + 1;
        var last = beforeRequest / ArrivalGrid.StepTicks;
        first = first < segment.First ? segment.First : first;
        last = last > segment.Last ? segment.Last : last;
        if (first <= last)
        {
            SetBits(taken, (int)first, (int)last);
        }
    }

    private static void SetBits(ulong[] bits, int first, int last)
    {
        var head = ulong.MaxValue << (first % 64);
        var tail = ulong.MaxValue >> (63 - (last % 64));
        var firstWord = first / 64;
        var lastWord = last / 64;
        if (firstWord == lastWord)
        {
            bits[firstWord] |= head & tail;
            return;
        }

        bits[firstWord] |= head;
        for (var word = firstWord + 1; word < lastWord; word++)
        {
            bits[word] = ulong.MaxValue;
        }

        bits[lastWord] |= tail;
    }
}

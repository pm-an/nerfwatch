using System.Numerics;

namespace SlackWater.Domain;

/// <summary>
/// A plan under construction: the step and berth of every call that has a place. The search calls this code millions of times
/// within a limited processor time in a Debug build, hence plain arrays and loops.
/// </summary>
internal sealed class DayPlanDraft
{
    private const int Absent = -1;
    private const int BitsPerWord = 64;

    private readonly DayPlanProblem problem;
    private readonly int[] steps;
    private readonly int[] berths;
    private readonly int[] columns;
    private readonly ulong[] channelFree;
    private readonly ulong[] berthFree;
    private readonly int lastBit = (DayPlanProblem.WordCount * BitsPerWord) - 1;

    public DayPlanDraft(DayPlanProblem problem)
    {
        this.problem = problem;
        steps = new int[problem.CallCount];
        berths = new int[problem.CallCount];
        columns = new int[problem.CallCount];
        channelFree = new ulong[DayPlanProblem.WordCount];
        berthFree = new ulong[DayPlanProblem.WordCount * problem.BerthCount];
        Array.Fill(steps, Absent);
    }

    /// <summary>How many pairs of calls were compared so far: a measure of processor time that is the same on every run.</summary>
    public long Work { get; private set; }

    internal readonly record struct Placement(int Step, int Berth, int Column);

    public bool IsPlaced(int call) => steps[call] != Absent;

    public int StepOf(int call) => steps[call];

    public int BerthOf(int call) => berths[call];

    public void Remove(int call) => steps[call] = Absent;

    public Placement PlacementOf(int call) => new(steps[call], berths[call], columns[call]);

    public void Restore(int call, Placement placement) => (steps[call], berths[call], columns[call]) = placement;

    public void CopyTo(DayPlanDraft other)
    {
        steps.CopyTo(other.steps, 0);
        berths.CopyTo(other.berths, 0);
        columns.CopyTo(other.columns, 0);
    }

    /// <summary>Places the call at its first free step from the given one on. The coin decides between berths that are free equally early.</summary>
    public bool TryPlace(int call, int fromStep, bool coin)
    {
        var bestStep = DayPlanProblem.NeverOpen;
        for (var version = 0; version < problem.VersionCount; version++)
        {
            var row = problem.Row(call, version);
            if (problem.FirstOpen[row] >= bestStep)
            {
                continue;
            }

            FindFreeSteps(problem.BlockedOffset(row));
            for (var berth = 0; berth < problem.BerthCount; berth++)
            {
                var step = FirstFreeStep(problem.OpenOffset(row), berth, fromStep);
                if (step < bestStep || (coin && step == bestStep && step != DayPlanProblem.NeverOpen))
                {
                    bestStep = step;
                    berths[call] = berth;
                    columns[call] = row * DayPlanProblem.NumbersPerPair;
                }
            }
        }

        steps[call] = bestStep == DayPlanProblem.NeverOpen ? Absent : bestStep;
        return IsPlaced(call);
    }

    private int FirstFreeStep(int openOffset, int berth, int fromStep)
    {
        var open = problem.Open;
        var berthOffset = berth * channelFree.Length;
        var word = fromStep / BitsPerWord;
        var wanted = ulong.MaxValue << (fromStep % BitsPerWord);
        for (; word < channelFree.Length; word++)
        {
            var free = open[openOffset + berthOffset + word] & channelFree[word] & berthFree[berthOffset + word] & wanted;
            if (free != 0)
            {
                return (word * BitsPerWord) + BitOperations.TrailingZeroCount(free);
            }

            wanted = ulong.MaxValue;
        }

        return DayPlanProblem.NeverOpen;
    }

    private void FindFreeSteps(int blockedOffset)
    {
        var blocked = problem.Blocked;
        var placedSteps = steps;
        var channel = channelFree;
        Array.Fill(channelFree, ulong.MaxValue);
        Array.Fill(berthFree, ulong.MaxValue);
        for (var other = 0; other < placedSteps.Length; other++)
        {
            var step = placedSteps[other];
            if (step == Absent)
            {
                continue;
            }

            var index = blockedOffset + columns[other];
            var berthIndex = index + (DayPlanProblem.ChannelRanges * 2);
            for (; index < berthIndex; index += 2)
            {
                var low = blocked[index] + step;
                var high = blocked[index + 1] + step;
                if (high >= 0 && low <= lastBit)
                {
                    Block(channel, 0, low, high);
                }
            }

            Block(berthFree, berths[other] * channelFree.Length, blocked[berthIndex] + step, blocked[berthIndex + 1] + step);
        }

        Work += placedSteps.Length;
    }

    private void Block(ulong[] mask, int offset, int low, int high)
    {
        if (high < 0 || low > lastBit || low > high)
        {
            return;
        }

        low = low < 0 ? 0 : low;
        high = high > lastBit ? lastBit : high;
        var first = offset + (low / BitsPerWord);
        var last = offset + (high / BitsPerWord);
        var fromLow = ulong.MaxValue << (low % BitsPerWord);
        var toHigh = ulong.MaxValue >> (BitsPerWord - 1 - (high % BitsPerWord));
        if (first == last)
        {
            mask[first] &= ~(fromLow & toHigh);
            return;
        }

        mask[first] &= ~fromLow;
        for (var word = first + 1; word < last; word++)
        {
            mask[word] = 0;
        }

        mask[last] &= ~toHigh;
    }
}

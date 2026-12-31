using System.Numerics;

namespace SlackWater.Domain;

/// <summary>
/// The day plan as integers. A call may arrive at a number of steps after its request. What the tide, the closures and the
/// fixed stays allow is a bit mask over those steps; what another call blocks is a fixed set of step ranges around that call.
/// </summary>
internal sealed class DayPlanProblem
{
    public const int ChannelRanges = 4;
    public const int NumbersPerPair = (ChannelRanges + 1) * 2;
    public const int NeverOpen = int.MaxValue;

    private const int BitsPerWord = 64;

    private readonly DayCall[] calls;
    private readonly HarbourRules[] versions;

    public DayPlanProblem(HarbourState state, DayCall[] calls)
    {
        this.calls = calls;
        versions = [.. state.Rules];
        BerthCount = state.Berths.Count;
        Open = new ulong[calls.Length * versions.Length * BerthCount * WordCount];
        Blocked = new int[calls.Length * versions.Length * calls.Length * versions.Length * NumbersPerPair];
        FirstOpen = new int[calls.Length * versions.Length];

        var checks = new HarbourChecks(state);
        for (var call = 0; call < calls.Length; call++)
        {
            FindOpenSteps(state.Berths, checks, call);
            for (var version = 0; version < versions.Length; version++)
            {
                FirstOpen[Row(call, version)] = FirstOpenStep(call, version);
                FindBlockedRanges(call, version);
            }
        }
    }

    public static int LastStep { get; } = SearchGrid.StepCount - 1;

    public static int WordCount { get; } = (LastStep / BitsPerWord) + 1;

    public int CallCount => calls.Length;

    public int VersionCount => versions.Length;

    public int BerthCount { get; }

    /// <summary>One bit per step, for every row and berth in that order.</summary>
    public ulong[] Open { get; }

    /// <summary>The first step with an open berth for every row, or <see cref="NeverOpen"/>.</summary>
    public int[] FirstOpen { get; }

    /// <summary>
    /// First and last blocked step relative to the step of the other call, for every row by every other row. The first ranges
    /// are blocked by the channel, the last one only at the same berth.
    /// </summary>
    public int[] Blocked { get; }

    /// <summary>A call under one version of the rules.</summary>
    public int Row(int call, int version) => (call * versions.Length) + version;

    public int OpenOffset(int row) => row * BerthCount * WordCount;

    public int BlockedOffset(int row) => row * calls.Length * versions.Length * NumbersPerPair;

    public int PriorityOf(int call) => calls[call].Priority;

    public double RequestedStep(int call) => (calls[call].Visit.RequestedArrival - calls[0].Visit.RequestedArrival) / SearchGrid.Step;

    public double StaySteps(int call) => calls[call].Visit.Stay / SearchGrid.Step;

    private void FindOpenSteps(IReadOnlyList<Berth> berths, HarbourChecks checks, int call)
    {
        var visit = calls[call].Visit;
        for (var step = 0; step <= LastStep; step++)
        {
            var passage = checks.PassageOf(visit, SearchGrid.ArrivalAt(visit, step));
            if (checks.BrokenByTime(visit, passage).Any())
            {
                continue;
            }

            var offset = OpenOffset(Row(call, Array.IndexOf(versions, passage.Rules)));
            for (var berth = 0; berth < berths.Count; berth++)
            {
                if (!checks.BrokenByBerth(visit, passage, berths[berth]).Any())
                {
                    Open[offset + (berth * WordCount) + (step / BitsPerWord)] |= 1UL << (step % BitsPerWord);
                }
            }
        }
    }

    private int FirstOpenStep(int call, int version)
    {
        var offset = OpenOffset(Row(call, version));
        var first = NeverOpen;
        for (var index = 0; index < BerthCount * WordCount; index++)
        {
            var word = Open[offset + index];
            if (word != 0)
            {
                first = Math.Min(first, (index % WordCount * BitsPerWord) + BitOperations.TrailingZeroCount(word));
            }
        }

        return first;
    }

    private void FindBlockedRanges(int call, int version)
    {
        for (var other = 0; other < calls.Length; other++)
        {
            for (var otherVersion = 0; otherVersion < versions.Length; otherVersion++)
            {
                var offset = BlockedOffset(Row(call, version)) + (Row(other, otherVersion) * NumbersPerPair);
                WriteRanges(offset, calls[call].Visit, versions[version], calls[other].Visit, versions[otherVersion]);
            }
        }
    }

    private void WriteRanges(int offset, Visit visit, HarbourRules rules, Visit other, HarbourRules otherRules)
    {
        var requestGap = other.RequestedArrival - visit.RequestedArrival;
        var bothTransits = rules.Transit + otherRules.Transit;
        var turnaround = rules.Turnaround > otherRules.Turnaround ? rules.Turnaround : otherRules.Turnaround;

        Write(0, -otherRules.Transit, rules.Transit);
        Write(1, other.Stay, other.Stay + bothTransits);
        Write(2, -visit.Stay - bothTransits, -visit.Stay);
        Write(3, other.Stay - visit.Stay - rules.Transit, other.Stay - visit.Stay + otherRules.Transit);
        Write(ChannelRanges, -visit.Stay - turnaround, other.Stay + turnaround);

        // An arrival is blocked when it lies strictly between these two distances from the arrival of the other call.
        void Write(int range, TimeSpan after, TimeSpan before)
        {
            Blocked[offset + (range * 2)] = StepBound(Math.Floor((requestGap + after) / SearchGrid.Step) + 1);
            Blocked[offset + (range * 2) + 1] = StepBound(Math.Ceiling((requestGap + before) / SearchGrid.Step) - 1);
        }
    }

    // Calls may be thousands of years apart. Beyond twice the horizon two calls cannot meet, so the bound keeps sums small.
    private static int StepBound(double steps) => (int)Math.Clamp(steps, -2 * SearchGrid.StepCount, 2 * SearchGrid.StepCount);
}

namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// For one candidate at one step: the steps this closes for every other candidate, in the channel and at the same berth.
/// The search asks for the same places again and again, so they are kept until they take too much memory.
/// </summary>
internal sealed class ConflictTable(DayPlanProblem problem)
{
    private const int WordsPerCandidate = 2 * StepSet.WordCount;
    private const int MaxKeptWords = 16_000_000;

    private readonly Candidate[] _candidates = problem.Candidates;
    private readonly ulong[]?[] _kept = new ulong[problem.Candidates.Length * SearchWindow.StepCount][];
    private int _keptWords;

    /// <summary>Where the steps closed for a candidate by the channel start.</summary>
    public static int ChannelSet(int candidate) => candidate * WordsPerCandidate;

    /// <summary>Where the steps closed for a candidate at the same berth start.</summary>
    public static int BerthSet(int candidate) => ChannelSet(candidate) + StepSet.WordCount;

    public ulong[] ClosedBy(int candidate, int step)
    {
        var index = (candidate * SearchWindow.StepCount) + step;
        return _kept[index] ?? Keep(index, Build(candidate, step));
    }

    private ulong[] Keep(int index, ulong[] closed)
    {
        if (_keptWords > MaxKeptWords)
        {
            Array.Clear(_kept);
            _keptWords = 0;
        }

        _keptWords += closed.Length;
        _kept[index] = closed;
        return closed;
    }

    private ulong[] Build(int candidate, int step)
    {
        var closed = new ulong[_candidates.Length * WordsPerCandidate];
        var passage = problem.PassageOf(candidate, step);
        var turnaround = problem.TurnaroundOf(candidate, step);
        for (var other = 0; other < _candidates.Length; other++)
        {
            var channel = closed.AsSpan(ChannelSet(other), StepSet.WordCount);
            var berth = closed.AsSpan(BerthSet(other), StepSet.WordCount);
            var visit = _candidates[other].Visit;
            foreach (var period in _candidates[other].RulePeriods)
            {
                CloseChannel(channel, visit, period, passage.Entry);
                CloseChannel(channel, visit, period, passage.Exit);

                var gap = Math.Max(turnaround.Ticks, period.Rules.Turnaround.Ticks);
                CloseBetween(berth, visit, period, passage.Stay.From - visit.Stay.Ticks - gap, passage.Stay.To + gap);
            }
        }

        return closed;
    }

    private static void CloseChannel(Span<ulong> channel, Visit visit, RulePeriod period, Period taken)
    {
        var transit = period.Rules.Transit.Ticks;
        if (transit == 0 || taken.From == taken.To)
        {
            return;
        }

        CloseBetween(channel, visit, period, taken.From, taken.To + transit);
        CloseBetween(channel, visit, period, taken.From - visit.Stay.Ticks - transit, taken.To - visit.Stay.Ticks);
    }

    /// <summary>Closes the arrivals strictly between two moments.</summary>
    private static void CloseBetween(Span<ulong> steps, Visit visit, RulePeriod period, long after, long before)
    {
        var requested = visit.RequestedArrival.UtcTicks;
        var first = Math.Max(period.From, FloorSteps(after - requested) + 1);
        var end = Math.Min(period.To, -FloorSteps(requested - before));
        if (first < end)
        {
            StepSet.AddRange(steps, (int)first, (int)end);
        }
    }

    private static long FloorSteps(long ticks)
    {
        var steps = ticks / SearchWindow.StepTicks;
        return steps * SearchWindow.StepTicks > ticks ? steps - 1 : steps;
    }
}

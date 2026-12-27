namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// How long the search goes on. The planner may not read a clock, so it counts its work. One unit is the time to look at
/// one window, about 17 nanoseconds in a debug build; the other weights were measured against it.
/// </summary>
internal sealed class SearchBudget(int calls, int lanes)
{
    /// <summary>About 4.5 seconds, less than half of what a plan may take, because other machines are slower.</summary>
    private const long MostWork = 260_000_000;

    private const long WorkPerPairOfCalls = 600_000;
    private const int WorkPerRound = 190;

    private readonly long _limit = Math.Min(MostWork, (long)calls * calls * WorkPerPairOfCalls);
    private readonly long _workPerRound = WorkPerRound + ((long)calls * (1 + lanes));

    /// <summary>The share of the budget that is used, 1 when it is gone.</summary>
    public double UsedBy(long rounds, long windowsTried) => ((rounds * _workPerRound) + windowsTried) / (double)_limit;
}

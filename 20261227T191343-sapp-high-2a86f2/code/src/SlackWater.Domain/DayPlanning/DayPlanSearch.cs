namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// Simulated annealing over schedules: a few fresh starts, then reheated rounds from the best plan so far.
/// Work is counted instead of timed, so the same input always gives the same plan.
/// </summary>
internal sealed class DayPlanSearch
{
    private const int FreshStarts = 3;
    private const int Reheats = 2;

    // Temperatures are in cost units. They were tuned on generated harbours of 18 to 40 calls.
    private const double StartTemperature = 2_500;
    private const double ReheatTemperature = 1_200;
    private const double SettleTemperature = 200;
    private const double EndTemperature = 5;
    private const double SettleFrom = 0.9;

    // The most work takes about half of the 10 seconds a plan may cost in a Debug build. Few calls need far less.
    private const double MostWork = 35_000_000;
    private const double WorkPerCubedCall = 4_000;
    private const int WorkPerMutation = 40;

    private readonly DeterministicRandom random = new();
    private readonly ScheduleMutator mutator;
    private readonly Schedule start;
    private readonly Schedule current;
    private readonly Schedule candidate;
    private readonly Schedule best;
    private readonly double totalWork;
    private readonly long lowestCost;
    private readonly int workPerMutation;
    private long mutations;

    public DayPlanSearch(CallOptions[] calls, int berthCount)
    {
        mutator = new ScheduleMutator(calls, berthCount, random);
        start = new Schedule(calls, berthCount);
        current = new Schedule(calls, berthCount);
        candidate = new Schedule(calls, berthCount);
        best = new Schedule(calls, berthCount);
        totalWork = Math.Min(MostWork, WorkPerCubedCall * Math.Pow(calls.Length, 3));
        lowestCost = calls.Sum(call => call.FirstOpenStep * call.CostPerStep);
        workPerMutation = WorkPerMutation + calls.Length;
    }

    private long WorkDone => candidate.Probes + (mutations * workPerMutation);

    public Schedule Run()
    {
        mutator.Fill(start);
        best.CopyFrom(start);
        for (var round = 0; round < FreshStarts; round++)
        {
            Anneal(start, StartTemperature, totalWork / 2 / FreshStarts);
        }

        for (var round = 0; round < Reheats; round++)
        {
            Anneal(best, ReheatTemperature, totalWork / 2 / Reheats);
        }

        return best;
    }

    private void Anneal(Schedule from, double hottest, double work)
    {
        current.CopyFrom(from);
        var workBefore = WorkDone;
        for (var progress = 0.0; progress < 1 && best.Cost > lowestCost; progress = (WorkDone - workBefore) / work)
        {
            mutations++;
            candidate.CopyFrom(current);
            var costLimit = current.Cost - (Temperature(hottest, progress) * Math.Log(random.Fraction()));
            mutator.Mutate(candidate, costLimit);
            if (candidate.Cost >= costLimit)
            {
                continue;
            }

            current.CopyFrom(candidate);
            if (current.Cost < best.Cost)
            {
                best.CopyFrom(current);
            }
        }
    }

    /// <summary>Cools slowly while the calls still change tides, then quickly while they only shift within one.</summary>
    private static double Temperature(double hottest, double progress) => progress < SettleFrom
        ? Between(hottest, SettleTemperature, progress / SettleFrom)
        : Between(SettleTemperature, EndTemperature, (progress - SettleFrom) / (1 - SettleFrom));

    private static double Between(double from, double to, double progress) => from * Math.Pow(to / from, progress);
}

namespace SlackWater.Domain;

/// <summary>
/// Ruin and recreate: take some calls out of the plan, put them back in another order, and keep the
/// result when it is not much worse. The seed is fixed, so the same day gives the same plan.
/// </summary>
internal sealed class DaySearch
{
    private const long WorkLimit = 56_000_000;
    private const long PatienceBase = 20_000;
    private const long PatiencePerCall = 1_000;
    private const double StartTemperature = 150;
    private const double EndTemperature = 30;
    private const int IterationEffort = 120;

    private readonly Candidate[] candidates;
    private readonly Random random = new(20270301);
    private readonly Scheduler scheduler;
    private readonly Ruin ruin;

    public DaySearch(Candidate[] candidates, int berthCount)
    {
        this.candidates = candidates;
        scheduler = new Scheduler(candidates, berthCount, random);
        ruin = new Ruin(candidates, berthCount, random);
    }

    public Placement[] Run()
    {
        var current = new Placement[candidates.Length];
        Array.Fill(current, Placement.None);
        scheduler.Complete(current, InsertionOrder.Requested);

        var best = (Placement[])current.Clone();
        var trial = new Placement[current.Length];
        var bound = candidates.Sum(LeastCost);
        var currentCost = CostOf(current);
        var bestCost = currentCost;
        var patience = PatienceBase + (PatiencePerCall * candidates.Length);
        long idle = 0;
        long iterations = 0;
        double effort = 0;

        while (bestCost > bound && idle++ < patience && effort < WorkLimit)
        {
            current.CopyTo(trial, 0);
            ruin.Apply(trial);
            scheduler.Complete(trial, (InsertionOrder)random.Next(5));
            effort = scheduler.Work + (IterationEffort * ++iterations);

            var cost = CostOf(trial);
            if (cost <= currentCost + Slack(effort / WorkLimit))
            {
                (current, trial) = (trial, current);
                currentCost = cost;
            }

            if (cost < bestCost)
            {
                bestCost = cost;
                current.CopyTo(best, 0);
                idle = 0;
            }
        }

        return best;
    }

    private static long LeastCost(Candidate candidate) =>
        candidate.CostOf(candidate.FirstOpenStep < 0 ? Placement.None : new Placement(0, candidate.FirstOpenStep));

    private long CostOf(Placement[] plan)
    {
        long cost = 0;
        for (var index = 0; index < plan.Length; index++)
        {
            cost += candidates[index].CostOf(plan[index]);
        }

        return cost;
    }

    private double Slack(double progress)
    {
        var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, Math.Min(1, progress));
        return -temperature * Math.Log(1 - random.NextDouble());
    }
}

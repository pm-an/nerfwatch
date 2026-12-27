namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// Simulated annealing. Each round takes a few calls out, puts them back one by one in the first place that is left,
/// and keeps the outcome when it is better or, less and less often, when it is somewhat worse. The last rounds only improve
/// on the best plan. The amount of work is counted, not timed, so that the same harbour always gets the same plan.
/// A few calls are settled long before many, so they get less of it.
/// The settings were found by trial on generated harbours of 18 to 40 calls.
/// </summary>
internal sealed class DayPlanSearch
{
    private const long MostWork = 110_000_000;
    private const int CallsForMostWork = 18;
    private const double AnnealingShare = 0.93;
    private const double StartHeat = 6000;
    private const double EndHeat = 300;
    private const double ForceShare = 0.6;
    private const double PassOverShare = 0.03;
    private const int LatestForcedDelay = 100;
    private const int MostTakenOut = 8;
    private const int MostLeftOutTried = 2;
    private const double LeastWeight = 0.3;
    private const int WorkPerRound = 40;
    private const int WorkPerRoundAndCall = 2;

    private readonly RepeatableRandom random = new();
    private readonly DayPlanProblem problem;
    private readonly DaySchedule schedule;
    private readonly int[] movable;
    private readonly List<int> waiting = [];
    private readonly double[] ranks;
    private readonly Placement?[] current;
    private readonly Placement?[] best;
    private long currentCost;
    private long bestCost;

    public DayPlanSearch(DayPlanProblem problem)
    {
        this.problem = problem;
        schedule = new DaySchedule(problem);
        movable = [.. problem.Options.Select(option => option.Call).Distinct()];
        ranks = new double[problem.CallCount];
        foreach (var call in movable)
        {
            schedule.PutFirst(call, 0, () => false);
        }

        (current, currentCost) = (schedule.Copy(), schedule.Cost);
        (best, bestCost) = (schedule.Copy(), schedule.Cost);
    }

    public IEnumerable<Placement> Run()
    {
        var most = MostWork * Math.Min(1, Math.Pow((double)movable.Length / CallsForMostWork, 3));
        var annealing = most * AnnealingShare;
        var least = CostWithoutOthers();
        while (schedule.Work < annealing && bestCost > least)
        {
            PlayRound(StartHeat * Math.Pow(EndHeat / StartHeat, schedule.Work / annealing));
        }

        best.CopyTo(current, 0);
        currentCost = bestCost;
        schedule.Restore(current, currentCost);
        while (schedule.Work < most && bestCost > least)
        {
            PlayRound(0);
        }

        return best.OfType<Placement>();
    }

    /// <summary>What the plan would cost if no call were in the way of another. No plan is cheaper.</summary>
    private long CostWithoutOthers() => Enumerable.Range(0, problem.CallCount).Sum(call =>
        schedule.OptionsOf(call) is [var first, ..]
            ? (long)first.Source.Open.FirstFrom(0) * problem.CostPerStep(call)
            : problem.CostLeftOut(call));

    /// <summary>The heat is about how much worse, in cost, a plan may become in one round.</summary>
    private void PlayRound(double heat)
    {
        Rearrange();
        if (schedule.Cost < bestCost)
        {
            bestCost = schedule.Cost;
            schedule.CopyTo(best);
        }

        if (schedule.Cost <= currentCost - (heat * Math.Log(1 - random.Fraction())))
        {
            currentCost = schedule.Cost;
            schedule.CopyTo(current);
        }
        else
        {
            schedule.Restore(current, currentCost);
        }
    }

    private void Rearrange()
    {
        schedule.CountWork(WorkPerRound + (WorkPerRoundAndCall * movable.Length));
        waiting.Clear();
        AddSomeLeftOut();
        var call = movable[random.Below(movable.Length)];
        if (random.Fraction() < ForceShare)
        {
            ForceIn(call);
        }
        else
        {
            TakeOutAround(call);
        }

        schedule.Refresh();
        PutWaitingBack();
    }

    private void AddSomeLeftOut()
    {
        foreach (var call in movable)
        {
            if (schedule[call] is null)
            {
                waiting.Add(call);
            }
        }

        while (waiting.Count > MostLeftOutTried)
        {
            waiting.RemoveAt(random.Below(waiting.Count));
        }
    }

    /// <summary>Puts a call in any place that is open to it and takes out the ships that are in the way.</summary>
    private void ForceIn(int call)
    {
        var latest = schedule[call] is { } present
            ? Math.Min(present.Step + LatestForcedDelay, ArrivalWindow.Steps)
            : ArrivalWindow.Steps;
        var options = schedule.OptionsOf(call);
        var option = options[random.Below(options.Length)];
        var berth = random.Below(problem.Berths.Length);
        var step = option.Source.OpenByBerth[berth].FirstFrom(random.Below(latest));
        if (step < 0 || step >= latest)
        {
            return;
        }

        if (schedule[call] is not null)
        {
            schedule.Remove(call);
        }

        waiting.Remove(call);
        var forced = new Placement(option, berth, step);
        foreach (var other in movable)
        {
            if (schedule[other] is { } place && DaySchedule.AreInConflict(forced, place))
            {
                schedule.Remove(other);
                waiting.Add(other);
            }
        }

        schedule.Put(forced);
    }

    /// <summary>Takes out a call and some of the ships that arrive around the same time.</summary>
    private void TakeOutAround(int call)
    {
        if (schedule[call] is not { } centre)
        {
            return;
        }

        foreach (var other in movable)
        {
            ranks[other] = schedule[other] is { } place
                ? Math.Abs(place.Entry - centre.Entry) * (LeastWeight + random.Fraction())
                : double.MaxValue;
        }

        for (var left = 1 + random.Below(MostTakenOut); left > 0; left--)
        {
            var nearest = call;
            foreach (var other in movable)
            {
                nearest = ranks[other] < ranks[nearest] ? other : nearest;
            }

            if (schedule[nearest] is null)
            {
                return;
            }

            ranks[nearest] = double.MaxValue;
            schedule.Remove(nearest);
            waiting.Add(nearest);
        }
    }

    /// <summary>In any order, or in an order in which a high priority usually goes first.</summary>
    private void PutWaitingBack()
    {
        var byPriority = random.Below(2) == 0;
        foreach (var call in waiting)
        {
            ranks[call] = byPriority ? -problem.CostPerStep(call) * (LeastWeight + random.Fraction()) : random.Fraction();
        }

        waiting.Sort((one, other) => ranks[one].CompareTo(ranks[other]));
        foreach (var call in waiting)
        {
            schedule.PutFirst(call, random.Below(problem.Berths.Length), () => random.Fraction() < PassOverShare);
        }
    }
}

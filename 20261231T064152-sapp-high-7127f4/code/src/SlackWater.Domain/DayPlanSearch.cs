namespace SlackWater.Domain;

/// <summary>
/// Simulated annealing over whole plans. Every round takes some ships out that meet in time, puts them back one by one at their
/// first free step in another order, and keeps the result when it is cheaper or, mostly early in the search, somewhat dearer.
/// </summary>
internal sealed class DayPlanSearch
{
    // Tuned on generated harbours. Costs and heat are in steps of the search grid times priority.
    private const int Seed = 1;
    private const double StartHeat = 1200;
    private const double EndHeat = 12;
    private const int MostTakenOut = 28;
    private const double SkipChance = 0.08;
    private const double DearShipChance = 0.3;
    private const double RequestNoise = 24;

    // The largest share of the ten seconds that one harbour may take, with room for a slower machine.
    private const long MostWork = 80_000_000;
    private const long WorkPerCubedCall = 8_000;

    private static readonly int LeftOutSteps = (int)(TimeSpan.FromMinutes(DayPlanCost.LeftOutMinutes) / SearchGrid.Step);

    private readonly DayPlanProblem problem;
    private readonly DayPlanDraft draft;
    private readonly DayPlanDraft best;
    private readonly Random random = new(Seed);
    private readonly long workLimit;
    private readonly int[] priorities;
    private readonly int[] lowestCosts;
    private readonly double[] requests;
    private readonly double[] stays;
    private readonly int[] takenOut;
    private readonly double[] sortKeys;
    private readonly DayPlanDraft.Placement[] before;
    private int takenOutCount;

    public DayPlanSearch(DayPlanProblem problem, int parts)
    {
        this.problem = problem;
        draft = new DayPlanDraft(problem);
        best = new DayPlanDraft(problem);
        var count = problem.CallCount;
        workLimit = Math.Min(MostWork, WorkPerCubedCall * count * count * count) / parts;
        priorities = [.. Enumerable.Range(0, count).Select(problem.PriorityOf)];
        lowestCosts = [.. Enumerable.Range(0, count).Select(LowestCostOf)];
        requests = [.. Enumerable.Range(0, count).Select(problem.RequestedStep)];
        stays = [.. Enumerable.Range(0, count).Select(problem.StaySteps)];
        takenOut = new int[count];
        sortKeys = new double[count];
        before = new DayPlanDraft.Placement[count];
    }

    private enum Order
    {
        Random,
        HighestPriority,
        FirstRequested,
        FirstArrived,
        ChosenShipFirst,
    }

    public DayPlanDraft Run()
    {
        var cost = PlaceInOrderOfRequest();
        var lowestCost = cost;
        var bound = lowestCosts.Sum();
        draft.CopyTo(best);
        for (long work = 0, rounds = 0; lowestCost > bound && work < workLimit; rounds++)
        {
            var heat = StartHeat * Math.Pow(EndHeat / StartHeat, (double)work / workLimit);
            cost += TryAnotherPlan(heat);

            // Choosing and sorting the ships of a round costs about as much as comparing one ship with all others twice.
            work = draft.Work + (2 * rounds * problem.CallCount);
            if (cost < lowestCost)
            {
                lowestCost = cost;
                draft.CopyTo(best);
            }
        }

        return best;
    }

    private int PlaceInOrderOfRequest()
    {
        var calls = Enumerable.Range(0, problem.CallCount).OrderBy(call => requests[call]).ToArray();
        foreach (var call in calls)
        {
            draft.TryPlace(call, 0, coin: false);
        }

        return calls.Sum(CostOf);
    }

    private int TryAnotherPlan(double heat)
    {
        var chosen = ChooseShip();
        TakeOutShipsAround(chosen);
        SortTakenOut(chosen);

        var oldCost = 0;
        var newCost = 0;
        for (var index = 0; index < takenOutCount; index++)
        {
            var call = takenOut[index];
            oldCost += CostOf(call);
            newCost += lowestCosts[call];
            before[index] = draft.PlacementOf(call);
        }

        for (var index = 0; index < takenOutCount; index++)
        {
            draft.Remove(takenOut[index]);
        }

        // Drawn beforehand, so that a plan that is already too dear can be given up halfway.
        var acceptable = oldCost - (heat * Math.Log(1 - random.NextDouble()));
        for (var index = 0; index < takenOutCount && newCost <= acceptable; index++)
        {
            var call = takenOut[index];
            Place(call);
            newCost += CostOf(call) - lowestCosts[call];
        }

        if (newCost <= acceptable)
        {
            return newCost - oldCost;
        }

        for (var index = 0; index < takenOutCount; index++)
        {
            draft.Restore(takenOut[index], before[index]);
        }

        return 0;
    }

    private void Place(int call)
    {
        var fromStep = 0;
        while (draft.TryPlace(call, fromStep, coin: random.Next(2) == 0))
        {
            if (draft.StepOf(call) == DayPlanProblem.LastStep || random.NextDouble() >= SkipChance)
            {
                return;
            }

            fromStep = draft.StepOf(call) + 1;
            draft.Remove(call);
        }

        if (fromStep > 0)
        {
            draft.TryPlace(call, 0, coin: false);
        }
    }

    private int ChooseShip()
    {
        var chosen = random.Next(problem.CallCount);
        if (random.NextDouble() < DearShipChance)
        {
            for (var draw = 0; draw < 2; draw++)
            {
                var other = random.Next(problem.CallCount);
                chosen = CostOf(other) > CostOf(chosen) ? other : chosen;
            }
        }

        return chosen;
    }

    private void TakeOutShipsAround(int chosen)
    {
        var centre = draft.IsPlaced(chosen) ? ArrivalOf(chosen) : requests[chosen] + random.Next(DayPlanProblem.LastStep);
        if (random.Next(2) == 0)
        {
            centre += stays[chosen];
        }

        for (var call = 0; call < takenOut.Length; call++)
        {
            takenOut[call] = call;
            sortKeys[call] = call == chosen ? double.MinValue : DistanceTo(centre, call);
        }

        Array.Sort(sortKeys, takenOut);
        takenOutCount = 1 + random.Next(Math.Min(takenOut.Length, MostTakenOut));
    }

    private double DistanceTo(double centre, int call)
    {
        if (!draft.IsPlaced(call))
        {
            return random.NextDouble() * RequestNoise;
        }

        var arrival = ArrivalOf(call);
        var distance = Math.Min(Math.Abs(arrival - centre), Math.Abs(arrival + stays[call] - centre));
        return distance * (0.5 + random.NextDouble());
    }

    private void SortTakenOut(int chosen)
    {
        // Bringing one ship forward while the others keep their order finds the most, so it gets the largest share.
        var order = (Order)Math.Min(random.Next(7), (int)Order.ChosenShipFirst);
        for (var index = 0; index < takenOutCount; index++)
        {
            var call = takenOut[index];
            sortKeys[index] = order switch
            {
                Order.Random => random.NextDouble(),
                Order.HighestPriority => (random.NextDouble() / 2) - priorities[call],
                Order.FirstRequested => requests[call],
                Order.FirstArrived => ArrivalOf(call) + (random.NextDouble() * RequestNoise),
                _ => call == chosen ? double.MinValue : ArrivalOf(call),
            };
        }

        Array.Sort(sortKeys, takenOut, 0, takenOutCount);
    }

    private double ArrivalOf(int call) => requests[call] + (draft.IsPlaced(call) ? draft.StepOf(call) : LeftOutSteps);

    private int CostOf(int call) => priorities[call] * (draft.IsPlaced(call) ? draft.StepOf(call) : LeftOutSteps);

    private int LowestCostOf(int call)
    {
        var first = Enumerable.Range(0, problem.VersionCount).Min(version => problem.FirstOpen[problem.Row(call, version)]);
        return problem.PriorityOf(call) * Math.Min(first, LeftOutSteps);
    }
}

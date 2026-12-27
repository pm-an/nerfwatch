namespace SlackWater.Domain;

/// <summary>
/// Looks for a cheap plan by taking some ships out and putting them back in another order, many times over.
/// It accepts a worse plan now and then, less and less often, to get out of dead ends.
/// Counted work limits it instead of a clock, and the random numbers have a fixed seed, so the same input gives the same plan.
/// </summary>
internal sealed class DayPlanSearch
{
    /// <summary>On harbours of 40 calls this is about 4 seconds of a Debug build, well within the 10 that a plan may take.</summary>
    private const long MostWork = 14_000_000;
    private const long MostWorkPerCall = 500_000;

    /// <summary>The extra cost, in priority times minutes, that is still acceptable at the start and at the end.</summary>
    private const double FirstTolerance = 3000;
    private const double LastTolerance = 250;
    private const int Seed = 1;

    private readonly DayPlanOptions[] calls;
    private readonly Random random = new(Seed);
    private readonly DayPlanDraft current;
    private readonly DayPlanDraft candidate;
    private readonly DayPlanDraft best;
    private readonly DayPlanRuin ruin;
    private readonly double[] ranks;
    private readonly int lowestCost;

    /// <param name="calls">The calls to place. Each has at least one option.</param>
    /// <param name="berthCount">The number of berths in the harbour.</param>
    public DayPlanSearch(DayPlanOptions[] calls, int berthCount)
    {
        this.calls = calls;
        current = new DayPlanDraft(calls, berthCount);
        candidate = new DayPlanDraft(calls, berthCount);
        best = new DayPlanDraft(calls, berthCount);
        ruin = new DayPlanRuin(calls, candidate, random);
        ranks = new double[calls.Length];
        lowestCost = calls.Sum(call => call.LowestCost);
    }

    public DayPlanDraft Run()
    {
        foreach (var call in Enumerable.Range(0, calls.Length).OrderBy(call => calls[call].RequestedArrival))
        {
            current.PlaceEarliest(call, null);
        }

        best.CopyFrom(current);
        var mostWork = Math.Min(MostWork, calls.Length * MostWorkPerCall);
        while (candidate.Work < mostWork && best.Cost > lowestCost)
        {
            TryAnother((double)candidate.Work / mostWork);
        }

        return best;
    }

    private void TryAnother(double progress)
    {
        var tolerance = FirstTolerance * Math.Pow(LastTolerance / FirstTolerance, progress);
        var limit = current.Cost - (tolerance * Math.Log(1 - random.NextDouble()));
        candidate.CopyFrom(current);
        ruin.TakeSomeOut();
        if (!RebuildBelow(limit))
        {
            return;
        }

        current.CopyFrom(candidate);
        if (current.Cost < best.Cost)
        {
            best.CopyFrom(current);
        }
    }

    /// <summary>Puts every call that is out back in, and gives up as soon as the plan must cost the limit or more.</summary>
    private bool RebuildBelow(double limit)
    {
        var order = Enumerable.Range(0, calls.Length).Where(call => !candidate.IsPlaced(call)).ToArray();
        long leastCost = candidate.Cost;
        var preference = random.Next(6);
        for (var index = 0; index < order.Length; index++)
        {
            var call = calls[order[index]];
            leastCost += call.LowestCost - call.CostOfLeavingOut;
            ranks[index] = Rank(call, preference);
        }

        Array.Sort(ranks, order, 0, order.Length);
        foreach (var call in order)
        {
            candidate.PlaceEarliest(call, random.Next(3) == 0 ? random : null);
            leastCost += candidate.CostOf(call) - calls[call].LowestCost;
            if (leastCost >= limit)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>A place in the order to put calls back, by one of several preferences that suit different harbours. Low goes first.</summary>
    private double Rank(DayPlanOptions call, int preference)
    {
        var chance = random.NextDouble();
        return preference switch
        {
            0 => chance,
            1 => call.RequestedArrival.UtcTicks + (chance * TimeSpan.FromHours(3).Ticks),
            2 => call.Arrivals[0] + (chance * TimeSpan.FromHours(6).Ticks),
            3 => call.Arrivals.Length * (0.5 + chance),
            4 => -call.CostOfLeavingOut * (0.5 + chance),
            _ => -call.CostOfLeavingOut / (double)call.Stay.Ticks * (0.5 + chance),
        };
    }
}

namespace SlackWater.Domain;

/// <summary>
/// Improves a plan by ruin and recreate: take out ships that use the channel one after the other, put them back one by
/// one at their first free slot in another order, and keep the result under simulated annealing.
/// </summary>
/// <remarks>
/// The effort is counted in steps of work and not in time, so that the same harbour always gives the same plan. One unit
/// takes about 0.15 microseconds in a Debug build, which leaves more than half of the ten seconds a plan may take.
/// </remarks>
internal sealed class PlanSearch
{
    private const int Seed = 20270301;
    private const long Effort = 34_000_000;
    private const int EffortPerRound = 28;
    private const int EffortPerShip = 1;

    private const double StartTemperature = 2000;
    private const double EndTemperature = 60;

    private const int MostTransitsRuined = 25;
    private const double ChanceToSpare = 0.5;
    private const double ChanceToAvoidBerth = 0.05;

    private readonly WaitingShip[] ships;
    private readonly Random random = new(Seed);
    private readonly Schedule best;
    private readonly double[][] urgencies;
    private readonly int[] open;
    private readonly double[] openUrgency;
    private readonly bool[] avoidedBerths;
    private Schedule current;
    private Schedule trial;
    private int openCount;

    public PlanSearch(WaitingShip[] ships, int berthCount)
    {
        this.ships = ships;
        current = new Schedule(ships, berthCount);
        trial = new Schedule(ships, berthCount);
        best = new Schedule(ships, berthCount);
        open = new int[ships.Length];
        openUrgency = new double[ships.Length];
        avoidedBerths = new bool[berthCount];
        urgencies =
        [
            [.. ships.Select(ship => -(double)ship.FirstArrival)],
            [.. ships.Select(ship => (double)ship.Priority)],
            [.. ships.Select(ship => (double)ship.Stay)],
            [.. ships.Select(ship => ship.Priority / (double)ship.Stay)],
        ];
    }

    public Schedule Run()
    {
        var lowestCost = ships.Sum(ship => ship.LowestCost);
        CollectLeftOut();
        var spent = Recreate(urgencies[0]);
        KeepTrial();
        while (spent < Effort && best.Cost > lowestCost)
        {
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, (double)spent / Effort);
            trial.CopyFrom(current);
            Ruin();
            spent += EffortPerRound + Recreate(PickUrgency());
            if (trial.Cost <= current.Cost - (temperature * Math.Log(1 - random.NextDouble())))
            {
                KeepTrial();
            }
        }

        return best;
    }

    private void KeepTrial()
    {
        (current, trial) = (trial, current);
        if (current.Cost < best.Cost)
        {
            best.CopyFrom(current);
        }
    }

    private void CollectLeftOut()
    {
        openCount = 0;
        for (var i = 0; i < ships.Length; i++)
        {
            if (trial[i] is null && ships[i].CanBePlaced)
            {
                open[openCount++] = i;
            }
        }
    }

    private void Ruin()
    {
        CollectLeftOut();
        var firstRuined = openCount;
        var firstTransit = random.Next(trial.TransitCount);
        var end = Math.Min(trial.TransitCount, firstTransit + random.Next(MostTransitsRuined) + 1);
        for (var i = firstTransit; i < end; i++)
        {
            var ship = trial.ShipOfTransit(i);
            var isSpared = random.NextDouble() < ChanceToSpare;
            if (!isSpared && Array.IndexOf(open, ship, firstRuined, openCount - firstRuined) < 0)
            {
                open[openCount++] = ship;
            }
        }

        for (var i = firstRuined; i < openCount; i++)
        {
            trial.Remove(open[i]);
        }
    }

    /// <summary>One of the fixed orders or, as often as those together, none: then the order is random.</summary>
    private double[]? PickUrgency()
    {
        var pick = random.Next(urgencies.Length * 2);
        return pick < urgencies.Length ? urgencies[pick] : null;
    }

    /// <summary>Places the open ships, the most urgent first, and now and then keeps one away from a berth.</summary>
    /// <returns>The effort it took.</returns>
    private long Recreate(double[]? urgency)
    {
        for (var i = 0; i < openCount; i++)
        {
            openUrgency[i] = urgency is null ? random.NextDouble() : -urgency[open[i]];
        }

        Array.Sort(openUrgency, open, 0, openCount);
        long spent = 0;
        for (var i = 0; i < openCount; i++)
        {
            for (var berth = 0; berth < avoidedBerths.Length; berth++)
            {
                avoidedBerths[berth] = random.NextDouble() < ChanceToAvoidBerth;
            }

            spent += EffortPerShip + trial.PlaceAtFirstFree(open[i], avoidedBerths);
        }

        return spent;
    }
}

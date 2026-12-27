namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// Simulated annealing that takes a few neighbouring ships out of the plan and puts them back in another order.
/// Effort is counted rather than timed, so the same harbour always gets the same plan.
/// </summary>
internal sealed class Search
{
    // About four seconds of processor time in a Debug build for the largest harbours, well inside the limit of ten.
    private const long WorkBudget = 13_000_000;
    private const int RoundBudget = 360_000;
    private const double StartTemperature = 5000;
    private const double EndTemperature = 50;
    private const int LargestRemoval = 12;
    private const int LeftOutRetries = 4;

    private readonly Schedule schedule;
    private readonly Ship[] ships;
    private readonly Random random = new(20270301);

    // The ships that can be planned at all. Neighbours in this list compete for the same water.
    private readonly int[] order;
    private readonly Comparison<int> byRequest;
    private readonly Comparison<int> byPlan;
    private readonly long lowestCost;
    private readonly int[] firstSteps;
    private readonly List<int> moved = [];
    private readonly List<(int Ship, int Berth, int Step)> previous = [];
    private readonly (int Berth, int Step)[] best;

    public Search(Schedule schedule, Ship[] ships)
    {
        this.schedule = schedule;
        this.ships = ships;
        order = [.. Enumerable.Range(0, ships.Length).Where(index => ships[index].Earliest >= 0)];
        byRequest = (one, other) => (ships[one].Requested, one).CompareTo((ships[other].Requested, other));
        byPlan = (one, other) => (PlannedAt(one), one).CompareTo((PlannedAt(other), other));
        lowestCost = ships.Sum(ship => (long)ship.Call.Priority
            * (ship.Earliest < 0 ? DayPlanCost.LeftOutMinutes : (long)(ArrivalGrid.Step * ship.Earliest).TotalMinutes));
        firstSteps = new int[ships.Length == 0 ? 0 : ships[0].Allowed.Length / StepSet.Words];
        best = new (int, int)[ships.Length];
    }

    public void Run()
    {
        // The first plan places the ships in order of request, each at its earliest step.
        Array.Sort(order, byRequest);
        foreach (var ship in order)
        {
            Insert(ship, explore: false);
        }

        var bestCost = Remember();
        for (var round = 0; round < RoundBudget && schedule.Work < WorkBudget && bestCost > lowestCost; round++)
        {
            var progress = Math.Max((double)schedule.Work / WorkBudget, (double)round / RoundBudget);
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, progress);
            var before = schedule.Cost;
            Rearrange();
            if (schedule.Cost - before > -temperature * Math.Log(1 - random.NextDouble()))
            {
                Revert();
            }
            else if (schedule.Cost < bestCost)
            {
                bestCost = Remember();
            }
        }

        Restore();
    }

    private void Rearrange()
    {
        Select();
        previous.Clear();
        foreach (var ship in moved)
        {
            if (schedule.IsPlaced(ship))
            {
                previous.Add((ship, schedule.BerthOf(ship), schedule.StepOf(ship)));
                schedule.Remove(ship);
            }
        }

        Shuffle();
        foreach (var ship in moved)
        {
            Insert(ship, explore: true);
        }
    }

    private void Select()
    {
        moved.Clear();
        // Ships are neighbours by the time they asked for, or now and then by the time they have at present.
        Array.Sort(order, random.Next(3) == 0 ? byPlan : byRequest);
        var size = Math.Min(2 + random.Next(LargestRemoval - 1), order.Length);
        // Either a tight run of neighbours or a looser pick from a window three times as wide.
        var width = random.Next(3) == 0 ? Math.Min(size * 3, order.Length) : size;
        var start = random.Next(order.Length - width + 1);
        for (var index = start; index < start + width && moved.Count < size; index++)
        {
            if (random.Next(start + width - index) < size - moved.Count)
            {
                moved.Add(order[index]);
            }
        }

        for (var attempt = 0; attempt < LeftOutRetries; attempt++)
        {
            var ship = order[random.Next(order.Length)];
            if (!schedule.IsPlaced(ship) && !moved.Contains(ship))
            {
                moved.Add(ship);
            }
        }
    }

    private long PlannedAt(int ship) =>
        ships[ship].Requested + (schedule.IsPlaced(ship) ? schedule.StepOf(ship) * ArrivalGrid.Step.Ticks : 0);

    private void Shuffle()
    {
        for (var index = moved.Count - 1; index > 0; index--)
        {
            var other = random.Next(index + 1);
            (moved[index], moved[other]) = (moved[other], moved[index]);
        }

        // Half of the time the order stays random; otherwise important ships tend to go first.
        if (random.Next(2) == 0)
        {
            for (var index = 1; index < moved.Count; index++)
            {
                var other = random.Next(index + 1);
                if (ships[moved[index]].Call.Priority > ships[moved[other]].Call.Priority)
                {
                    (moved[index], moved[other]) = (moved[other], moved[index]);
                }
            }
        }
    }

    private void Insert(int ship, bool explore)
    {
        schedule.FindFree(ship, firstSteps);
        var chosen = -1;
        var chosenScore = int.MaxValue;
        var anyBerth = explore && random.Next(8) == 0;
        for (var berth = 0; berth < firstSteps.Length; berth++)
        {
            if (firstSteps[berth] < 0)
            {
                continue;
            }

            var score = anyBerth ? random.Next(1000) : firstSteps[berth] + (explore ? random.Next(4) : 0);
            if (score < chosenScore)
            {
                (chosen, chosenScore) = (berth, score);
            }
        }

        if (chosen >= 0)
        {
            schedule.Place(ship, chosen, firstSteps[chosen]);
        }
    }

    private void Revert()
    {
        Clear(moved);
        foreach (var (ship, berth, step) in previous)
        {
            schedule.Place(ship, berth, step);
        }
    }

    private long Remember()
    {
        for (var ship = 0; ship < ships.Length; ship++)
        {
            best[ship] = schedule.IsPlaced(ship) ? (schedule.BerthOf(ship), schedule.StepOf(ship)) : (-1, 0);
        }

        return schedule.Cost;
    }

    private void Restore()
    {
        Clear(order);
        foreach (var ship in order)
        {
            if (best[ship].Berth >= 0)
            {
                schedule.Place(ship, best[ship].Berth, best[ship].Step);
            }
        }
    }

    private void Clear(IEnumerable<int> some)
    {
        foreach (var ship in some)
        {
            if (schedule.IsPlaced(ship))
            {
                schedule.Remove(ship);
            }
        }
    }
}

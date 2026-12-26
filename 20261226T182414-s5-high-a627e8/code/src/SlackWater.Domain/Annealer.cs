using System.Runtime.InteropServices;

namespace SlackWater.Domain;

/// <summary>
/// Improves a schedule by moving a few ships at a time. A change that costs more is sometimes kept,
/// less often as the temperature falls, so that the search can leave a plan no single change improves.
/// </summary>
internal sealed class Annealer(Ship[] ships, HarbourSchedule schedule, Random random)
{
    private const double SkipChance = 0.05;
    private const int MostNeighbours = 8;
    private const int ChangeWork = 8;
    private readonly Berthing?[] before = new Berthing?[ships.Length];
    private readonly double[] ranks = new double[ships.Length];
    private readonly int[] neighbours = new int[ships.Length];
    private readonly List<int> lifted = [];

    /// <summary>What the plan would cost if no waiting ship were in the way of another.</summary>
    public long LowestCost { get; } = ships.Sum(ship => ship.LowestCost);

    /// <summary>The cheapest plan met while the temperature, in units of cost, falls from hot to cold.</summary>
    public Plan Anneal(long work, double hot, double cold)
    {
        var best = new Plan(schedule);
        var start = schedule.Work;
        while (schedule.Work - start < work && best.Cost > LowestCost)
        {
            schedule.Work += ChangeWork;
            var temperature = hot * Math.Pow(cold / hot, (schedule.Work - start) / (double)work);
            lifted.Clear();
            if (!TryChange(schedule.Cost - (long)(temperature * Math.Log(1 - random.NextDouble()))))
            {
                Undo();
            }

            if (schedule.Cost < best.Cost)
            {
                best = new Plan(schedule);
            }
        }

        return best;
    }

    /// <summary>Lets a random ship arrive earlier at the expense of others. False when the plan would cost more than allowed.</summary>
    private bool TryChange(long highestCost)
    {
        var ship = random.Next(ships.Length);
        var choices = ships[ship].Choices;
        var earlier = schedule.Placed[ship] is { } current ? ships[ship].FirstChoiceFrom(current.Arrival) : choices.Length;
        if (earlier == 0)
        {
            return true;
        }

        var wanted = choices[random.Next(earlier)];
        Lift(ship);
        var claims = random.Next(2) == 0;
        if (claims)
        {
            Claim(wanted[random.Next(wanted.Length)]);
        }
        else
        {
            LiftNeighbours(wanted[0].Arrival);
        }

        OrderOthers();
        return PlaceLifted(claims ? 1 : 0, highestCost);
    }

    private void Claim(Berthing berthing)
    {
        while (schedule.FindBlocker(berthing) is { } blocker)
        {
            Lift(blocker.Ship);
        }

        schedule.Place(berthing);
    }

    /// <summary>Lifts some of the ships that come or go around a time, mostly the nearest ones.</summary>
    private void LiftNeighbours(long time)
    {
        schedule.Work += ships.Length / 2;
        var count = 0;
        foreach (var berthing in schedule.Placed)
        {
            if (berthing is not null)
            {
                var distance = Math.Min(Math.Abs(berthing.Arrival - time), Math.Abs(berthing.Departure - time));
                ranks[count] = distance * random.NextDouble();
                neighbours[count] = berthing.Ship;
                count++;
            }
        }

        Array.Sort(ranks, neighbours, 0, count);
        var chosen = Math.Min(count, random.Next(MostNeighbours) + 1);
        for (var index = 0; index < chosen; index++)
        {
            Lift(neighbours[index]);
        }
    }

    private void Lift(int ship)
    {
        before[ship] = schedule.Placed[ship];
        schedule.Remove(ship);
        lifted.Add(ship);
    }

    /// <summary>Puts the lifted ships, except the one that wanted to move, in one of three orders: random, dearest first or as they were.</summary>
    private void OrderOthers()
    {
        var order = random.Next(3);
        var others = CollectionsMarshal.AsSpan(lifted)[1..];
        for (var index = 0; index < others.Length; index++)
        {
            var ship = others[index];
            ranks[index] = order switch
            {
                0 => random.NextDouble(),
                1 => -ships[ship].LeftOutCost * (0.5 + random.NextDouble()),
                _ => before[ship]!.Arrival,
            };
        }

        ranks.AsSpan(0, others.Length).Sort(others);
    }

    /// <summary>Finds a new place for the lifted ships from an index on. Gives up as soon as the plan must cost more than allowed.</summary>
    private bool PlaceLifted(int from, long highestCost)
    {
        var margin = highestCost - schedule.Cost;
        for (var index = from; index < lifted.Count; index++)
        {
            margin += ships[lifted[index]].LeftOutCost - ships[lifted[index]].LowestCost;
        }

        for (var index = from; index < lifted.Count; index++)
        {
            var ship = ships[lifted[index]];
            var berthing = schedule.FindFree(ship, ship.LowestCost + margin, random, SkipChance);
            if (berthing is not null)
            {
                schedule.Place(berthing);
            }

            margin -= (berthing?.Cost ?? ship.LeftOutCost) - ship.LowestCost;
            if (margin < 0)
            {
                return false;
            }
        }

        return true;
    }

    private void Undo()
    {
        foreach (var ship in lifted)
        {
            schedule.Remove(ship);
        }

        foreach (var ship in lifted)
        {
            if (before[ship] is { } berthing)
            {
                schedule.Place(berthing);
            }
        }
    }
}

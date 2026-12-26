using System.Numerics;

namespace SlackWater.Domain;

/// <summary>
/// Simulated annealing: take some calls out, put them back at their cheapest free slots, and keep the result when it is
/// better or not much worse. The effort is counted in operations, so the outcome does not depend on the machine.
/// </summary>
internal sealed class DayPlanSearch
{
    // Together these keep a large harbour well under the processor limit in a Debug build.
    private const double Effort = 700_000_000;
    private const double MoveEffort = 200;
    private const double RowEffortPerOption = 1.6;

    private const int Seed = 1;
    private const double StartTemperature = 3_000;
    private const double EndTemperature = 150;
    private const double ForceChance = 0.5;
    private const double SkipChance = 0.05;
    private const int MostRemoved = 10;
    private const double LeastDistanceWeight = 0.2;
    private const double LeftOutMinutes = 4_320;

    private readonly ConflictTable table;
    private readonly double[] leftOutCosts;
    private readonly int[] chosen;
    private readonly ulong[][] blocking;
    private readonly ulong[] nothingBlocked;
    private readonly List<int> waiting = [];
    private readonly int[] order;
    private readonly double[] orderKeys;
    private readonly Random random = new(Seed);
    private double spent;
    private double cost;

    public DayPlanSearch(ConflictTable table, IEnumerable<int> priorities)
    {
        this.table = table;
        leftOutCosts = [.. priorities.Select(priority => priority * LeftOutMinutes)];
        cost = leftOutCosts.Sum();
        nothingBlocked = new ulong[table.WordCount];
        chosen = new int[table.CallCount];
        Array.Fill(chosen, ConflictTable.NoOption);
        blocking = new ulong[table.CallCount][];
        Array.Fill(blocking, nothingBlocked);
        order = new int[table.CallCount];
        orderKeys = new double[table.CallCount];
    }

    /// <summary>The option of every call in the best plan found, or <see cref="ConflictTable.NoOption"/>.</summary>
    public int[] Run()
    {
        var best = (int[])chosen.Clone();
        var bestCost = cost;
        while (spent < Effort && bestCost > 0)
        {
            var temperature = StartTemperature * Math.Pow(EndTemperature / StartTemperature, spent / Effort);
            Move(cost - (temperature * Math.Log(1 - random.NextDouble())));
            if (cost < bestCost)
            {
                bestCost = cost;
                chosen.CopyTo(best, 0);
            }
        }

        return best;
    }

    private void Move(double costLimit)
    {
        spent += MoveEffort;
        var previous = (int[])chosen.Clone();
        CollectWaiting();
        if (random.NextDouble() < ForceChance)
        {
            ForceCheaperSlot();
        }
        else
        {
            RemoveNeighbours();
        }

        if (!TryPlaceWaiting(costLimit))
        {
            Restore(previous);
        }
    }

    private void CollectWaiting()
    {
        waiting.Clear();
        for (var call = 0; call < chosen.Length; call++)
        {
            if (chosen[call] == ConflictTable.NoOption)
            {
                waiting.Add(call);
            }
        }
    }

    /// <summary>Gives one call a cheaper slot and takes out every call in its way.</summary>
    private void ForceCheaperSlot()
    {
        var call = RandomCallWithCost();
        var first = table.FirstOption(call);
        var end = chosen[call] == ConflictTable.NoOption ? table.EndOption(call) : chosen[call];
        if (end == first)
        {
            return;
        }

        var target = random.Next(first, end);
        var conflicts = RowOf(target);
        waiting.Remove(call);
        Choose(call, target);
        for (var other = 0; other < chosen.Length; other++)
        {
            if (other != call && chosen[other] != ConflictTable.NoOption && ConflictTable.Contains(conflicts, chosen[other]))
            {
                Remove(other);
            }
        }
    }

    private int RandomCallWithCost()
    {
        var call = random.Next(chosen.Length);
        for (var tries = 1; tries < chosen.Length && CostOf(call) <= 0; tries++)
        {
            call = (call + 1) % chosen.Length;
        }

        return call;
    }

    /// <summary>Takes out calls that arrive around the same time, with some chance in which ones.</summary>
    private void RemoveNeighbours()
    {
        var moment = MomentOf(random.Next(chosen.Length));
        for (var call = 0; call < chosen.Length; call++)
        {
            order[call] = call;
            orderKeys[call] = Math.Abs(MomentOf(call) - moment) * (LeastDistanceWeight + random.NextDouble());
        }

        Array.Sort(orderKeys, order);
        var count = Math.Min(random.Next(1, MostRemoved + 1), order.Length);
        for (var index = 0; index < count; index++)
        {
            if (chosen[order[index]] != ConflictTable.NoOption)
            {
                Remove(order[index]);
            }
        }
    }

    private long MomentOf(int call) =>
        table.ArrivalOf(chosen[call] == ConflictTable.NoOption ? table.FirstOption(call) : chosen[call]);

    /// <summary>Places the waiting calls, urgent ones usually first. False as soon as the plan must exceed the limit.</summary>
    private bool TryPlaceWaiting(double costLimit)
    {
        var settledCost = cost;
        for (var index = 0; index < waiting.Count; index++)
        {
            var call = waiting[index];
            settledCost -= leftOutCosts[call];
            order[index] = call;
            orderKeys[index] = -leftOutCosts[call] * random.NextDouble();
        }

        Array.Sort(orderKeys, order, 0, waiting.Count);
        for (var index = 0; index < waiting.Count && settledCost <= costLimit; index++)
        {
            var call = order[index];
            Choose(call, CheapestFree(call));
            settledCost += CostOf(call);
        }

        return settledCost <= costLimit;
    }

    /// <summary>The cheapest free option, now and then passing one over so that the search sees other berths and times.</summary>
    private int CheapestFree(int call)
    {
        for (var word = table.FirstWord(call); word < table.EndWord(call); word++)
        {
            var blocked = table.Unused[word];
            foreach (var row in blocking)
            {
                blocked |= row[word];
            }

            spent += blocking.Length;
            for (var free = ~blocked; free != 0; free &= free - 1)
            {
                if (random.NextDouble() >= SkipChance)
                {
                    return (word * ConflictTable.WordBits) + BitOperations.TrailingZeroCount(free);
                }
            }
        }

        return ConflictTable.NoOption;
    }

    private void Remove(int call)
    {
        waiting.Add(call);
        Choose(call, ConflictTable.NoOption);
    }

    private void Restore(int[] previous)
    {
        for (var call = 0; call < chosen.Length; call++)
        {
            if (chosen[call] != previous[call])
            {
                Choose(call, previous[call]);
            }
        }
    }

    private void Choose(int call, int option)
    {
        cost -= CostOf(call);
        chosen[call] = option;
        blocking[call] = option == ConflictTable.NoOption ? nothingBlocked : RowOf(option);
        cost += CostOf(call);
    }

    private double CostOf(int call) => chosen[call] == ConflictTable.NoOption ? leftOutCosts[call] : table.CostOf(chosen[call]);

    private ulong[] RowOf(int option)
    {
        if (!table.HasRow(option))
        {
            spent += RowEffortPerOption * table.OptionCount;
        }

        return table.Row(option);
    }
}

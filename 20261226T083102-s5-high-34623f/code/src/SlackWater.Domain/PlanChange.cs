namespace SlackWater.Domain;

/// <summary>One random change to a plan: some calls are taken out, then every call without a place is placed again in a new order.</summary>
internal sealed class PlanChange(IReadOnlyList<PlaceableCall> calls, Random random)
{
    private const int SeedCandidates = 4;
    private const double ClearSlotChance = 0.7;
    private const double ExtraRemovalChance = 0.05;
    private const int MostRemoved = 25;
    private const double NearbyRemovalChance = 0.6;
    private const double SkipChance = 0.05;
    private static readonly long WidestSpread = TimeSpan.FromHours(24).Ticks;
    private static readonly long WidestOrderNoise = TimeSpan.FromHours(24).Ticks;

    private readonly int[] _removed = new int[calls.Count];
    private readonly double[] _ranks = new double[calls.Count];
    private int _count;
    private int? _first;

    public void RemoveSome(DaySchedule schedule)
    {
        _count = 0;
        for (var call = 0; call < calls.Count; call++)
        {
            if (!schedule.IsPlaced(call))
            {
                _removed[_count++] = call;
            }
        }

        var seed = CostlyCall(schedule);
        if (random.NextDouble() < ClearSlotChance)
        {
            _first = seed;
            ClearEarlierSlot(schedule, seed);
        }
        else
        {
            _first = null;
            RemoveNearby(schedule, seed);
        }
    }

    /// <summary>Places the calls until the plan can no longer cost less than the limit. Returns the number of placements tried.</summary>
    public int PlaceRemoved(DaySchedule schedule, double costLimit)
    {
        Rank();
        Array.Sort(_ranks, _removed, 0, _count);
        var savings = 0L;
        for (var index = 0; index < _count; index++)
        {
            savings += schedule.LargestSaving(_removed[index]);
        }

        var placed = 0;
        while (placed < _count && schedule.Cost - savings < costLimit)
        {
            var call = _removed[placed++];
            savings -= schedule.LargestSaving(call);
            schedule.PlaceEarliest(call, random, SkipChance);
        }

        return placed;
    }

    private int CostlyCall(DaySchedule schedule)
    {
        var costly = random.Next(calls.Count);
        for (var candidate = 1; candidate < SeedCandidates; candidate++)
        {
            var other = random.Next(calls.Count);
            if (schedule.CostOf(other) > schedule.CostOf(costly))
            {
                costly = other;
            }
        }

        return costly;
    }

    /// <summary>Takes out the calls that keep the seed from a random slot no later than its own.</summary>
    private void ClearEarlierSlot(DaySchedule schedule, int seed)
    {
        var requested = calls[seed].Visit.RequestedArrival.UtcTicks;
        var latest = schedule.IsPlaced(seed) ? schedule.Arrival(seed) : requested + DayPlanLimits.LongestDelay.Ticks;
        Remove(schedule, seed);
        var steps = random.NextInt64(((latest - requested) / DayPlanLimits.StepTicks) + 1);
        var arrival = requested + (steps * DayPlanLimits.StepTicks);
        var windows = calls[seed].Windows;
        var window = Array.Find(windows, candidate => candidate.Last >= arrival) ?? windows[^1];
        arrival = Math.Clamp(arrival, window.First, window.Last);
        var berth = window.Berths[random.Next(window.Berths.Length)];
        for (var call = 0; call < calls.Count; call++)
        {
            if (schedule.IsPlaced(call)
                && (schedule.Blocks(call, seed, window, berth, arrival) || random.NextDouble() < ExtraRemovalChance))
            {
                Remove(schedule, call);
            }
        }
    }

    /// <summary>Takes out the seed and calls that move around a random moment of its wait.</summary>
    private void RemoveNearby(DaySchedule schedule, int seed)
    {
        var requested = calls[seed].Visit.RequestedArrival.UtcTicks;
        var latest = schedule.IsPlaced(seed) ? schedule.Arrival(seed) : requested + RandomTicks(DayPlanLimits.LongestDelay.Ticks);
        var moment = random.Next(3) switch
        {
            0 => requested,
            1 => latest,
            _ => requested + RandomTicks(latest - requested),
        };
        var spread = RandomTicks(WidestSpread);
        var limit = _count + 1 + random.Next(MostRemoved);
        Remove(schedule, seed);
        var offset = random.Next(calls.Count);
        for (var index = 0; index < calls.Count && _count < limit; index++)
        {
            var call = (index + offset) % calls.Count;
            if (schedule.IsPlaced(call)
                && (Math.Abs(schedule.Arrival(call) - moment) < spread || Math.Abs(schedule.Departure(call) - moment) < spread)
                && random.NextDouble() < NearbyRemovalChance)
            {
                Remove(schedule, call);
            }
        }
    }

    private void Remove(DaySchedule schedule, int call)
    {
        if (schedule.IsPlaced(call))
        {
            schedule.Remove(call);
            _removed[_count++] = call;
        }
    }

    private void Rank()
    {
        var order = random.Next(3);
        var noise = RandomTicks(WidestOrderNoise);
        for (var index = 0; index < _count; index++)
        {
            var call = _removed[index];
            var chance = random.NextDouble();
            _ranks[index] = order switch
            {
                _ when call == _first => double.NegativeInfinity,
                0 => chance,
                1 => chance - calls[call].Priority,
                _ => calls[call].Visit.RequestedArrival.UtcTicks + (chance * noise),
            };
        }
    }

    private long RandomTicks(long limit) => (long)(random.NextDouble() * limit);
}

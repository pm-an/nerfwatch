namespace SlackWater.Domain;

/// <summary>
/// Simulated annealing. Each change moves one call and finds new places for the calls in its way. A change that raises the
/// cost is kept with a chance that falls as the heat falls. Some runs start empty, the others improve on the best plan so far.
/// </summary>
internal sealed class PlanSearch(SlotChoices choices)
{
    private const int Seed = 1;
    private const int FreshRuns = 4;
    private const int RepeatRuns = 4;
    private const double FreshHeat = 500;
    private const double RepeatHeat = 150;
    private const double FinalHeat = 20;
    private const int ChangesPerHeat = 64;
    private const double QuietestBerthShare = 0.9;
    private const double PushShare = 0.25;

    /// <summary>Limits the processor time without reading a clock, so that every machine finds the same plan.</summary>
    private const long MaxWork = 360_000_000;
    private const long MaxWorkPerCall = 12_000_000;

    private readonly Random _random = new(Seed);
    private readonly int[] _movable = [.. Enumerable.Range(0, choices.CallCount).Where(call => choices.SlotsByCall[call].Length > 0)];
    private HarbourSchedule _best = new(choices);

    public IReadOnlyList<PlannedStay> Run()
    {
        if (_movable.Length == 0)
        {
            return [];
        }

        for (var run = 0; run < FreshRuns; run++)
        {
            Anneal(new HarbourSchedule(choices), FreshHeat);
        }

        for (var run = 0; run < RepeatRuns; run++)
        {
            Anneal(_best.Copy(), RepeatHeat);
        }

        return _best.ToStays();
    }

    private void Anneal(HarbourSchedule schedule, double startHeat)
    {
        var budget = (double)Math.Min(MaxWork, MaxWorkPerCall * _movable.Length) / (FreshRuns + RepeatRuns);
        while (schedule.Work < budget)
        {
            var heat = startHeat * Math.Pow(FinalHeat / startHeat, schedule.Work / budget);
            for (var change = 0; change < ChangesPerHeat; change++)
            {
                Change(schedule, heat);
                if (schedule.Cost < _best.Cost)
                {
                    _best = schedule.Copy();
                }
            }
        }
    }

    private void Change(HarbourSchedule schedule, double heat)
    {
        var allowance = -heat * Math.Log(1 - _random.NextDouble());
        var limit = schedule.Cost + allowance;
        var call = _movable[_random.Next(_movable.Length)];
        var slots = choices.SlotsByCall[call];
        var affordable = CountUpTo(slots, schedule.Delay(call) + (allowance / choices.Priority(call)));
        if (affordable == 0)
        {
            return;
        }

        schedule.Begin();
        schedule.Lift(call);
        var slot = slots[_random.Next(affordable)];
        var berth = ChooseBerth(schedule, call, slot);
        schedule.LiftConflicts(call, slot, berth);
        schedule.Settle(call, schedule.SlideForward(call, slot, berth), berth);
        for (var position = 1; position < schedule.LiftedCount && schedule.Cost <= limit; position++)
        {
            if (_random.NextDouble() < PushShare)
            {
                Push(schedule, position, limit);
            }
            else
            {
                Replace(schedule, position, limit);
            }
        }

        if (schedule.Cost > limit)
        {
            schedule.Rollback();
        }
    }

    private static int CountUpTo(int[] slots, double latest)
    {
        var index = Array.BinarySearch(slots, (int)Math.Min(latest, SlotChoices.SlotCount));
        return index >= 0 ? index + 1 : ~index;
    }

    private int ChooseBerth(HarbourSchedule schedule, int call, int slot)
    {
        var firstBerth = _random.Next(choices.BerthCount);
        return _random.NextDouble() < QuietestBerthShare
            ? schedule.QuietestBerth(call, slot, firstBerth)
            : choices.BerthsFrom(firstBerth).First(berth => choices.IsAllowed(call, slot, berth));
    }

    /// <summary>Moves a call back at its berth until only calls that did not move yet are in its way, and lifts those.</summary>
    private static void Push(HarbourSchedule schedule, int position, double limit)
    {
        var (call, oldSlot, berth) = schedule.TakeLifted(position, schedule.EarliestLifted(position));
        if (schedule.FirstUnsettled(call, oldSlot, berth, limit) is { } slot)
        {
            schedule.LiftConflicts(call, slot, berth);
            schedule.Settle(call, slot, berth);
        }
        else
        {
            schedule.LeaveOut(call);
        }
    }

    private void Replace(HarbourSchedule schedule, int position, double limit)
    {
        var (call, _, _) = schedule.TakeLifted(position, _random.Next(position, schedule.LiftedCount));
        if (schedule.FirstFree(call, _random.Next(choices.BerthCount), limit) is { } free)
        {
            schedule.Settle(call, free.Slot, free.Berth);
        }
        else
        {
            schedule.LeaveOut(call);
        }
    }
}

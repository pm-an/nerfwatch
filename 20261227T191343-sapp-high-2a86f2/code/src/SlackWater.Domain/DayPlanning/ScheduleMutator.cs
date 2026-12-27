using SlackWater.Domain.Planning;

namespace SlackWater.Domain.DayPlanning;

/// <summary>Turns a schedule into a neighbour: takes some calls out and puts them back, one by one, each at its first free slot.</summary>
internal sealed class ScheduleMutator(CallOptions[] calls, int berthCount, DeterministicRandom random)
{
    private const int MostRemoved = 12;
    private const double UnrelatedChance = 0.2;
    private const double RetryLeftOutChance = 0.2;
    private const double SkipSlotChance = 0.03;
    private const int MostSkippedSteps = 24;
    private const double OtherBerthChance = 0.1;
    private const int InsertionOrders = 7;

    private readonly int[] nearest = new int[calls.Length];
    private readonly double[] distances = new double[calls.Length];
    private readonly int[] absent = new int[calls.Length];
    private readonly double[] insertionKeys = new double[calls.Length];
    private int absentCount;

    /// <summary>Places the calls by priority, each at its first free slot.</summary>
    public void Fill(Schedule schedule)
    {
        foreach (var call in Enumerable.Range(0, calls.Length).OrderByDescending(call => calls[call].CostPerStep))
        {
            if (schedule.TryFindSlot(call, 0, PlanningGrid.StepCount, 0, out var berth, out var step))
            {
                schedule.Place(call, berth, step);
            }
        }
    }

    /// <summary>Stops, with calls still left out, as soon as the schedule can no longer cost less than the limit.</summary>
    public void Mutate(Schedule schedule, double costLimit)
    {
        absentCount = 0;
        PickLeftOut(schedule);
        RemoveSome(schedule);
        var insertionOrder = random.Below(InsertionOrders);
        for (var index = 0; index < absentCount; index++)
        {
            insertionKeys[index] = InsertionKey(insertionOrder, calls[absent[index]]);
        }

        Array.Sort(insertionKeys, absent, 0, absentCount);
        InsertAbsent(schedule, costLimit);
    }

    private void InsertAbsent(Schedule schedule, double costLimit)
    {
        // What the calls may cost together on top of their earliest slots.
        var spareCost = costLimit - schedule.Cost;
        for (var index = 0; index < absentCount; index++)
        {
            spareCost += calls[absent[index]].MostSaved;
        }

        for (var index = 0; index < absentCount && spareCost > 0; index++)
        {
            var costBefore = schedule.Cost;
            Insert(schedule, absent[index], spareCost);
            spareCost -= calls[absent[index]].MostSaved - (costBefore - schedule.Cost);
        }
    }

    // Looking for a slot for a call that did not fit is the slowest step, so only some of them get a new chance each time.
    private void PickLeftOut(Schedule schedule)
    {
        for (var call = 0; call < calls.Length; call++)
        {
            if (!schedule.IsPlaced(call) && random.Fraction() < RetryLeftOutChance)
            {
                absent[absentCount++] = call;
            }
        }
    }

    private void RemoveSome(Schedule schedule)
    {
        var placedCount = SortByDistance(schedule, PickCentre(schedule));
        var removedCount = Math.Min(1 + random.Below(MostRemoved), placedCount);
        for (var index = 0; index < removedCount; index++)
        {
            schedule.Remove(nearest[index]);
            absent[absentCount++] = nearest[index];
        }
    }

    /// <summary>A moment at which some call could move if the calls around it made room.</summary>
    private long PickCentre(Schedule schedule)
    {
        var call = random.Below(calls.Length);
        var options = calls[call];
        var last = schedule.IsPlaced(call) ? schedule.StepOf(call) : PlanningGrid.StepCount - 1;
        var arrival = options.ArrivalAt(options.FirstOpenStep + random.Below(last - options.FirstOpenStep + 1));
        return random.Below(2) == 0 ? arrival : arrival + options.StayTicks;
    }

    /// <summary>Orders the placed calls by how close, more or less, they pass the channel to the moment. Sometimes the order is random.</summary>
    private int SortByDistance(Schedule schedule, long centre)
    {
        var isUnrelated = random.Fraction() < UnrelatedChance;
        var count = 0;
        for (var call = 0; call < calls.Length; call++)
        {
            if (!schedule.IsPlaced(call))
            {
                continue;
            }

            var arrival = calls[call].ArrivalAt(schedule.StepOf(call));
            var distance = Math.Min(Math.Abs(arrival - centre), Math.Abs(arrival + calls[call].StayTicks - centre));
            nearest[count] = call;
            distances[count++] = isUnrelated ? random.Fraction() : distance * (0.5 + random.Fraction());
        }

        Array.Sort(distances, nearest, 0, count);
        return count;
    }

    // No single order leads to every good plan, so the search draws one each time.
    private double InsertionKey(int insertionOrder, CallOptions call) => insertionOrder switch
    {
        0 => random.Fraction(),
        1 => random.Fraction() - call.CostPerStep,
        2 => call.ArrivalAt(call.FirstOpenStep),
        3 => -(double)call.Visit.Draught,
        4 => -call.CostPerStep / (double)call.StayTicks * (0.7 + random.Fraction()),
        5 => ((double)call.ArrivalAt(call.FirstOpenStep) / TimeSpan.TicksPerHour) - (call.CostPerStep * random.Fraction()),
        _ => -call.StayTicks * random.Fraction(),
    };

    // Skipping a slot now and then finds plans in which a call waits so that another can go first.
    private void Insert(Schedule schedule, int call, double spareCost)
    {
        var tooLateStep = calls[call].FirstOpenStep + Math.Ceiling(spareCost / calls[call].CostPerStep);
        var endStep = (int)Math.Min(PlanningGrid.StepCount, tooLateStep);
        var firstBerth = random.Fraction() < OtherBerthChance ? random.Below(berthCount) : 0;
        var isFound = schedule.TryFindSlot(call, 0, endStep, firstBerth, out var berth, out var step);
        while (isFound && random.Fraction() < SkipSlotChance)
        {
            var from = Math.Min(step + 1 + random.Below(MostSkippedSteps), PlanningGrid.StepCount);
            isFound = schedule.TryFindSlot(call, from, endStep, firstBerth, out berth, out step);
        }

        if (isFound)
        {
            schedule.Place(call, berth, step);
        }
    }
}

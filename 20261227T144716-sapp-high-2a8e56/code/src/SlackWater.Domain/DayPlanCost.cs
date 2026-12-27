namespace SlackWater.Domain;

/// <summary>What a day plan costs: waiting time weighed by priority.</summary>
public static class DayPlanCost
{
    private const int LeftOutMinutes = 4320;

    public static long OfWaiting(int priority, long minutes) => priority * minutes;

    public static long OfLeavingOut(int priority) => OfWaiting(priority, LeftOutMinutes);

    public static long Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? OfWaiting(call.Priority, (long)(arrival - call.Visit.RequestedArrival).TotalMinutes)
            : OfLeavingOut(call.Priority));
    }
}

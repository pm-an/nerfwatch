namespace SlackWater.Domain;

public static class DayPlanCost
{
    private const int LeftOutMinutes = 4320;

    public static int Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? OfWait(call.Priority, (int)(arrival - call.Visit.RequestedArrival).TotalMinutes)
            : OfLeavingOut(call.Priority));
    }

    internal static int OfWait(int priority, int minutes) => priority * minutes;

    internal static int OfLeavingOut(int priority) => priority * LeftOutMinutes;
}

namespace SlackWater.Domain;

public static class DayPlanCost
{
    private const int MinutesForLeavingOut = 4320;

    public static int Of(IEnumerable<DayCall> calls, IEnumerable<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? OfWaiting(call.Priority, (int)(arrival - call.Visit.RequestedArrival).TotalMinutes)
            : OfLeavingOut(call.Priority));
    }

    internal static int OfWaiting(int priority, int minutes) => priority * minutes;

    internal static int OfLeavingOut(int priority) => priority * MinutesForLeavingOut;
}

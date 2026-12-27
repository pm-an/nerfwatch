namespace SlackWater.Domain;

public static class DayPlanCost
{
    private const int MinutesForLeavingOut = 4320;

    public static int Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? OfWaiting(call, (int)(arrival - call.Visit.RequestedArrival).TotalMinutes)
            : OfLeavingOut(call));
    }

    internal static int OfWaiting(DayCall call, int minutes) => call.Priority * minutes;

    internal static int OfLeavingOut(DayCall call) => call.Priority * MinutesForLeavingOut;
}

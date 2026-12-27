namespace SlackWater.Domain;

public static class DayPlanCost
{
    private const int LeftOutMinutes = 4320;

    public static int Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var arrivals = plan.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? OfWaiting(call, arrival)
            : OfLeavingOut(call));
    }

    public static int OfWaiting(DayCall call, DateTimeOffset arrival) =>
        call.Priority * (int)(arrival - call.Visit.RequestedArrival).TotalMinutes;

    public static int OfLeavingOut(DayCall call) => call.Priority * LeftOutMinutes;
}

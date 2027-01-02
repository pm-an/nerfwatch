namespace SlackWater.Domain;

public static class DayPlanCost
{
    internal const int LeftOutMinutes = 4320;

    public static int Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var arrivals = plan.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => call.Priority * (arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? (int)(arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
    }
}

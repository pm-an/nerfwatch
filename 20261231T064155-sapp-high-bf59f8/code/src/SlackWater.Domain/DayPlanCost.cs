namespace SlackWater.Domain;

/// <summary>Waiting costs its priority per minute; a call without a place costs as much as three days of waiting.</summary>
public static class DayPlanCost
{
    public const int LeftOutMinutes = 4320;

    public static long Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => (long)call.Priority * (arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? (long)(arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
    }
}

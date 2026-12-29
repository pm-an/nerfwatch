namespace SlackWater.Domain;

/// <summary>Priority times the minutes a call waits; a call left out counts as waiting three days.</summary>
public static class DayPlanCost
{
    public const int LeftOutMinutes = 3 * 24 * 60;

    public static long Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => call.Priority * (arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? (long)(arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
    }
}

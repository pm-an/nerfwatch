namespace SlackWater.Domain;

public static class DayPlanCost
{
    internal const int LeftOutMinutes = 4320;

    /// <summary>Priority times minutes of waiting, summed; a call without a stay counts as a long wait.</summary>
    public static long Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => call.Priority * (arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? (long)(arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
    }
}

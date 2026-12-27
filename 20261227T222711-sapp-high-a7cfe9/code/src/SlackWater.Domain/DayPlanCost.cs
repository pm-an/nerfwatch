namespace SlackWater.Domain;

/// <summary>What a day plan costs: priority times the minutes of waiting, summed over the calls.</summary>
public static class DayPlanCost
{
    /// <summary>The wait that a call without a place counts for.</summary>
    public const int LeftOutMinutes = 4320;

    public static long Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => call.Priority * (arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? (long)(arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
    }
}

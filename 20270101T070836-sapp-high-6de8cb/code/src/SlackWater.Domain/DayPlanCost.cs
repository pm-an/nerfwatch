namespace SlackWater.Domain;

public static class DayPlanCost
{
    public const int LeftOutMinutes = 4320;

    /// <summary>Priority times waiting minutes, with a fixed number of minutes for each call left out.</summary>
    public static long Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        ArgumentNullException.ThrowIfNull(calls);
        ArgumentNullException.ThrowIfNull(stays);
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => call.Priority * (arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? (long)(arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
    }
}

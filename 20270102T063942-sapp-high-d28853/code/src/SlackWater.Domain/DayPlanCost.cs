namespace SlackWater.Domain;

public static class DayPlanCost
{
    internal const int LeftOutMinutes = 4320;

    /// <summary>Priority times minutes of waiting, summed; a call without a stay counts as three days.</summary>
    public static int Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        ArgumentNullException.ThrowIfNull(calls);
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        var cost = calls.Sum(call => call.Priority * (arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? (long)(arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
        return (int)Math.Min(cost, int.MaxValue);
    }
}

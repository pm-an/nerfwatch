namespace SlackWater.Domain;

public static class DayPlanCost
{
    /// <summary>What it costs to leave a call of priority 1 out, in minutes of waiting.</summary>
    public const int LeftOutMinutes = 4320;

    /// <summary>The minutes every call waits, or the price of leaving it out, times its priority.</summary>
    public static int Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => call.Priority * (arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? (int)(arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
    }
}

namespace SlackWater.Domain;

/// <summary>Priority times the minutes a ship waits, or times 4,320 when it gets no place.</summary>
public static class DayPlanCost
{
    public const int LeftOutMinutes = 4320;

    public static int Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        var total = calls.Sum(call => call.Priority * (arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? (long)(arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
        return (int)Math.Min(total, int.MaxValue);
    }
}

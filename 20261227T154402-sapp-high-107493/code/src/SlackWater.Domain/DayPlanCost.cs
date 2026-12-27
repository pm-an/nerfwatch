namespace SlackWater.Domain;

/// <summary>Priority times the minutes of waiting, with a fixed wait for a call that is left out.</summary>
public static class DayPlanCost
{
    public const int LeftOutMinutes = 4320;

    public static long Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => call.Priority * (arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? (long)(arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
    }
}

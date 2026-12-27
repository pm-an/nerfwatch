namespace SlackWater.Domain;

/// <summary>What a day plan costs: priority times minutes of waiting, or a fixed wait for a call that is left out.</summary>
public static class DayPlanCost
{
    internal const int LeftOutMinutes = 4320;

    public static long Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? call.Priority * (long)(arrival - call.Visit.RequestedArrival).TotalMinutes
            : call.Priority * (long)LeftOutMinutes);
    }
}

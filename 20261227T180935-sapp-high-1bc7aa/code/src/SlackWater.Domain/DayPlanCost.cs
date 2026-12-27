namespace SlackWater.Domain;

/// <summary>What a day plan costs: priority times the minutes waited, or a fixed wait for a call without a place.</summary>
public static class DayPlanCost
{
    private const int LeftOutMinutes = 4320;

    public static int LeftOut(int priority) => priority * LeftOutMinutes;

    public static int Planned(int priority, TimeSpan delay) => priority * (int)delay.TotalMinutes;

    public static int Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? Planned(call.Priority, arrival - call.Visit.RequestedArrival)
            : LeftOut(call.Priority));
    }
}

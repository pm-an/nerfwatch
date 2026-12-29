namespace SlackWater.Domain;

/// <summary>What a day plan costs: waiting minutes, weighted by priority.</summary>
public static class DayCost
{
    public const int LeftOutMinutes = 4320;

    public static int Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => call.Priority * (arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? (int)(arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
    }
}

namespace SlackWater.Domain;

/// <summary>The waiting a day plan leaves behind, weighted by priority. Lower is better.</summary>
public static class DayPlanCost
{
    internal const int LeftOutMinutes = 4320;

    public static int Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        var total = calls.Sum(call => (long)call.Priority
            * (arrivals.TryGetValue(call.Visit.CallId, out var arrival)
                ? (long)(arrival - call.Visit.RequestedArrival).TotalMinutes
                : LeftOutMinutes));
        return (int)Math.Min(total, int.MaxValue);
    }
}

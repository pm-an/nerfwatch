namespace SlackWater.Domain;

public static class DayPlanCost
{
    /// <summary>The cost of leaving a call out, as minutes of waiting.</summary>
    public const int LeftOutMinutes = 4320;

    /// <summary>The priority of every call times the minutes it waits, or the minutes for being left out.</summary>
    public static int Of(IEnumerable<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => call.Priority * MinutesOf(call.Visit, arrivals));
    }

    private static int MinutesOf(Visit visit, Dictionary<Guid, DateTimeOffset> arrivals) =>
        arrivals.TryGetValue(visit.CallId, out var arrival) ? (int)(arrival - visit.RequestedArrival).TotalMinutes : LeftOutMinutes;
}

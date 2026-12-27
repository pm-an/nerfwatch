namespace SlackWater.Domain;

public static class DayPlanCost
{
    internal const int LeftOutMinutes = 4320;

    /// <summary>The priority of each call times its minutes of waiting, or times a fixed number when the plan leaves it out.</summary>
    public static int Of(IEnumerable<DayCall> calls, IEnumerable<PlannedStay> plan)
    {
        var arrivals = plan.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => call.Priority * WaitingMinutes(call.Visit, arrivals));
    }

    private static int WaitingMinutes(Visit visit, Dictionary<Guid, DateTimeOffset> arrivals) =>
        arrivals.TryGetValue(visit.CallId, out var arrival) ? (int)(arrival - visit.RequestedArrival).TotalMinutes : LeftOutMinutes;
}

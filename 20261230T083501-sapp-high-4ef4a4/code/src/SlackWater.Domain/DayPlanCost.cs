namespace SlackWater.Domain;

public static class DayPlanCost
{
    internal const int LeftOutMinutes = 4320;

    public static int Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => call.Priority * WaitingMinutes(call.Visit, arrivals));
    }

    private static int WaitingMinutes(Visit visit, Dictionary<Guid, DateTimeOffset> arrivals) =>
        arrivals.TryGetValue(visit.CallId, out var arrival)
            ? (int)(arrival - visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes;
}

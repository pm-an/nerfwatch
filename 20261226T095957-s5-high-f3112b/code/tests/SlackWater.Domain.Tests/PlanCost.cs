namespace SlackWater.Domain.Tests;

internal static class PlanCost
{
    private const long LeftOutMinutes = 4320;

    public static long Of(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan) =>
        calls.Sum(call => call.Priority * Delay(call.Visit, plan.SingleOrDefault(stay => stay.CallId == call.Visit.CallId)?.Arrival));

    /// <summary>The cost of giving each call its suggested slot in the given order.</summary>
    public static long OneByOne(HarbourState harbour, IEnumerable<DayCall> calls)
    {
        var planner = new VisitPlanner();
        var cost = 0L;
        foreach (var call in calls)
        {
            var slot = planner.Suggest(harbour, call.Visit);
            cost += call.Priority * Delay(call.Visit, slot?.Arrival);
            if (slot is not null)
            {
                var stay = new PlannedStay(call.Visit.CallId, slot.BerthCode, slot.Arrival, call.Visit.Stay);
                harbour = harbour with { PlannedStays = [.. harbour.PlannedStays, stay] };
            }
        }

        return cost;
    }

    private static long Delay(Visit visit, DateTimeOffset? arrival) =>
        arrival is null ? LeftOutMinutes : (long)(arrival.Value - visit.RequestedArrival).TotalMinutes;
}

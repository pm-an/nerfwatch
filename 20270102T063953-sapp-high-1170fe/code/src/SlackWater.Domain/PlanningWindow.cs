namespace SlackWater.Domain;

public static class PlanningWindow
{
    /// <summary>From the first requested arrival to the last departure that a suggestion or a day plan can give these visits.</summary>
    public static Period Of(IReadOnlyCollection<Visit> visits) => new(
        visits.Min(visit => visit.RequestedArrival),
        visits.Max(visit => ArrivalSteps.At(visit.RequestedArrival, ArrivalSteps.Count - 1).Shift(visit.Stay)));
}

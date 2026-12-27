namespace SlackWater.Domain;

/// <summary>The arrivals that a suggestion or a day plan may give a visit.</summary>
public static class ArrivalSearch
{
    internal static readonly TimeSpan Step = TimeSpan.FromMinutes(5);

    private static readonly TimeSpan LongestWait = TimeSpan.FromHours(48);

    /// <summary>From the first moment the ship can be at a berth to the last.</summary>
    public static Period PossibleStays(Visit visit) =>
        new(visit.RequestedArrival, visit.RequestedArrival.Shift(LongestWait).Shift(visit.Stay));

    internal static IEnumerable<DateTimeOffset> ArrivalsToTry(Visit visit)
    {
        var last = visit.RequestedArrival.Shift(LongestWait);
        for (var wait = TimeSpan.Zero; wait <= last - visit.RequestedArrival; wait += Step)
        {
            yield return visit.RequestedArrival + wait;
        }
    }
}

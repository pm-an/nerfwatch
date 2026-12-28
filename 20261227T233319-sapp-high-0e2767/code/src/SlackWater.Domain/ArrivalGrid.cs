namespace SlackWater.Domain;

/// <summary>The arrivals a search tries: every 5 minutes for 48 hours, both ends included.</summary>
public static class ArrivalGrid
{
    public const int Count = 577;

    public static readonly TimeSpan Step = TimeSpan.FromMinutes(5);

    public static readonly TimeSpan LongestDelay = (Count - 1) * Step;

    public static DateTimeOffset Arrival(Visit visit, int step) => visit.RequestedArrival + (step * Step);
}

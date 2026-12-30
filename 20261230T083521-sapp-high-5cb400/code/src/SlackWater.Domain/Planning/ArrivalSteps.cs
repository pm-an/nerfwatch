namespace SlackWater.Domain.Planning;

/// <summary>The arrivals a suggestion or a day plan may give: every five minutes for 48 hours, both ends included.</summary>
internal static class ArrivalSteps
{
    public const int Count = (48 * 60 / 5) + 1;

    public static readonly long Length = TimeSpan.FromMinutes(5).Ticks;

    public static long Arrival(Visit visit, int step) => visit.RequestedArrival.UtcTicks + (step * Length);
}

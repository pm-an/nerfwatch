namespace SlackWater.Domain;

/// <summary>The arrivals that are tried: every 5 minutes from the requested one for 48 hours.</summary>
internal static class ArrivalSteps
{
    public const int Minutes = 5;
    public const int Count = (48 * 60 / Minutes) + 1;
    public const long Ticks = Minutes * TimeSpan.TicksPerMinute;

    public static long ArrivalAt(Visit visit, int step) => visit.RequestedArrival.UtcTicks + (step * Ticks);
}

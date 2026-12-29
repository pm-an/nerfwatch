namespace SlackWater.Domain;

/// <summary>The arrivals a suggestion or a day plan may choose: the requested one and every step after it.</summary>
internal static class ArrivalSteps
{
    public const int Minutes = 5;
    public const int Last = 48 * 60 / Minutes;
    public const int Count = Last + 1;

    public static long ArrivalAt(Visit visit, int step) =>
        visit.RequestedArrival.UtcTicks + (step * Minutes * TimeSpan.TicksPerMinute);
}

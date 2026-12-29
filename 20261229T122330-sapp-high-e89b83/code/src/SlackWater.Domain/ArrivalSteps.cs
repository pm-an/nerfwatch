namespace SlackWater.Domain;

/// <summary>The arrivals a suggestion or a day plan may choose: every 5 minutes for 48 hours, both ends included.</summary>
internal static class ArrivalSteps
{
    public const int MinutesPerStep = 5;
    public const long TicksPerStep = MinutesPerStep * TimeSpan.TicksPerMinute;
    public const int Count = (48 * 60 / MinutesPerStep) + 1;

    /// <summary>In ticks, because a requested arrival can lie so late that its last steps have no date.</summary>
    public static long Ticks(Visit visit, int step) =>
        visit.RequestedArrival.UtcTicks + (step * TicksPerStep);

    public static DateTimeOffset Arrival(Visit visit, int step) =>
        visit.RequestedArrival.AddMinutes(step * MinutesPerStep);
}

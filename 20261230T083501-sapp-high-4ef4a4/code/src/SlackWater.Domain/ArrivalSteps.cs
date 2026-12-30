namespace SlackWater.Domain;

/// <summary>The arrivals that are tried for a ship: every 5 minutes for 48 hours, both ends included.</summary>
internal static class ArrivalSteps
{
    public const int Count = (48 * 60 / Minutes) + 1;
    public const int Minutes = 5;
    public const long Ticks = Minutes * TimeSpan.TicksPerMinute;

    /// <summary>How many of the steps end before the last possible date.</summary>
    public static int Available(DateTimeOffset requested) =>
        (int)Math.Min(Count, ((DateTimeOffset.MaxValue.Ticks - Math.Max(requested.Ticks, requested.UtcTicks)) / Ticks) + 1);

    public static DateTimeOffset At(DateTimeOffset requested, int step) => requested.AddTicks(step * Ticks);
}

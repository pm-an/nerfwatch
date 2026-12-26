namespace SlackWater.Domain;

internal static class DayPlanLimits
{
    public const long LeftOutMinutes = 4320;
    public const long StepTicks = 5 * TimeSpan.TicksPerMinute;
    public static readonly TimeSpan LongestDelay = TimeSpan.FromHours(48);
}

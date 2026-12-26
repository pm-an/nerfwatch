namespace SlackWater.Domain;

internal static class DayPlanTerms
{
    public const long LeftOutMinutes = 4320;
    public static readonly TimeSpan Step = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan Horizon = TimeSpan.FromHours(48);
}

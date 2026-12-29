namespace SlackWater.Domain;

/// <summary>The arrivals a suggestion or a day plan may use: the requested one plus whole steps.</summary>
public static class PlanningGrid
{
    internal const int StepMinutes = 5;
    internal const int LastStep = 48 * 60 / StepMinutes;
    internal const long StepTicks = StepMinutes * TimeSpan.TicksPerMinute;

    /// <summary>How long after the requested arrival the latest one may be.</summary>
    public static TimeSpan Horizon { get; } = TimeSpan.FromTicks(LastStep * StepTicks);
}

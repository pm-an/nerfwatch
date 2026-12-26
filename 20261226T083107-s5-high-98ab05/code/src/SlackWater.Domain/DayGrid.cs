namespace SlackWater.Domain;

/// <summary>The arrivals a day plan may use, counted in steps after the requested arrival.</summary>
internal static class DayGrid
{
    public const int Steps = (48 * 60 / StepMinutes) + 1;
    public const int Words = (Steps + 63) / 64;
    public const int MissedSteps = 4320 / StepMinutes;
    private const int StepMinutes = 5;

    public static readonly long StepTicks = TimeSpan.FromMinutes(StepMinutes).Ticks;

    public static DateTimeOffset Arrival(DateTimeOffset requested, int step) => requested.AddTicks(step * StepTicks);
}

namespace SlackWater.Domain;

/// <summary>The arrivals a suggestion or a day plan may choose from, counted from the requested arrival.</summary>
internal static class ArrivalSteps
{
    public const int StepMinutes = 5;
    public const int Count = (48 * 60 / StepMinutes) + 1;
    public const long Ticks = StepMinutes * TimeSpan.TicksPerMinute;

    /// <summary>How many of the steps still fall inside the calendar.</summary>
    public static int CountFrom(long requested) =>
        (int)Math.Min(Count, ((DateTimeOffset.MaxValue.UtcTicks - requested) / Ticks) + 1);

    public static DateTimeOffset At(long requested, int step) => new(requested + (step * Ticks), TimeSpan.Zero);
}

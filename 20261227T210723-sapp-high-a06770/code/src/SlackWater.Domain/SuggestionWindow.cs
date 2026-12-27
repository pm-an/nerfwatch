namespace SlackWater.Domain;

/// <summary>The arrivals that a suggestion or a day plan may choose from: steps after the requested arrival.</summary>
public static class SuggestionWindow
{
    /// <summary>How long after the requested arrival a slot may still begin.</summary>
    public static readonly TimeSpan Length = TimeSpan.FromHours(48);

    internal static readonly long StepTicks = TimeSpan.FromMinutes(5).Ticks;

    private static readonly int LastStep = (int)(Length.Ticks / StepTicks);

    /// <summary>The number of steps, fewer than usual only where the calendar ends.</summary>
    internal static int StepCount(long requested) =>
        (int)Math.Min(LastStep, (DateTimeOffset.MaxValue.UtcTicks - requested) / StepTicks) + 1;
}

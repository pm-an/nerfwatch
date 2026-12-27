namespace SlackWater.Domain;

/// <summary>The arrivals that are tried for a call: every 5 minutes from the requested one, for 48 hours.</summary>
public static class ArrivalGrid
{
    internal const int StepMinutes = 5;

    internal const int LastStep = 48 * 60 / StepMinutes;

    internal const long StepTicks = StepMinutes * TimeSpan.TicksPerMinute;

    /// <summary>How long after the requested arrival a slot is looked for.</summary>
    public static TimeSpan Horizon { get; } = TimeSpan.FromTicks(LastStep * StepTicks);
}

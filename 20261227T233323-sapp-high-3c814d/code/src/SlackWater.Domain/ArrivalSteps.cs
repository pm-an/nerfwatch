namespace SlackWater.Domain;

/// <summary>The arrivals a suggestion or a day plan may use: every step from the requested one, both ends included.</summary>
public static class ArrivalSteps
{
    internal static readonly TimeSpan Step = TimeSpan.FromMinutes(5);

    public static readonly TimeSpan Horizon = TimeSpan.FromHours(48);

    internal static readonly int Count = (int)(Horizon / Step) + 1;

    internal static long Ticks(DateTimeOffset requested, int step) => requested.UtcTicks + step * Step.Ticks;
}

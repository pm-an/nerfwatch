namespace SlackWater.Domain;

/// <summary>The arrivals a planner tries: every 5 minutes for 48 hours, both ends included.</summary>
public static class ArrivalSteps
{
    public const int Minutes = 5;

    public static readonly TimeSpan Horizon = TimeSpan.FromHours(48);

    internal const long Ticks = Minutes * TimeSpan.TicksPerMinute;

    internal static readonly int Count = (int)(Horizon.Ticks / Ticks) + 1;

    internal static long ArrivalAt(Visit visit, int step) => visit.RequestedArrival.UtcTicks + (step * Ticks);
}

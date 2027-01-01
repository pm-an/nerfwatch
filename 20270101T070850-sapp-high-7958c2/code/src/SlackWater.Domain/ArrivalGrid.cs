namespace SlackWater.Domain;

/// <summary>The arrivals that a suggestion and a day plan may choose from: every 5 minutes for 48 hours, both ends included.</summary>
public static class ArrivalGrid
{
    internal const int StepMinutes = 5;
    internal const int StepCount = (48 * 60 / StepMinutes) + 1;
    internal const long StepTicks = StepMinutes * TimeSpan.TicksPerMinute;

    public static TimeSpan Length { get; } = TimeSpan.FromMinutes((StepCount - 1) * StepMinutes);

    internal static long ArrivalAt(Visit visit, int step) => visit.RequestedArrival.UtcTicks + (step * StepTicks);

    internal static long LastArrival(long requested) => requested + Length.Ticks;
}

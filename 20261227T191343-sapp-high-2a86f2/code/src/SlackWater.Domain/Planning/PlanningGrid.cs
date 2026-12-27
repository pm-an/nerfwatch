namespace SlackWater.Domain.Planning;

/// <summary>The arrivals a suggestion or a day plan may use: every 5 minutes for 48 hours, both ends included.</summary>
internal static class PlanningGrid
{
    public const int StepMinutes = 5;
    public const int StepCount = (48 * 60 / StepMinutes) + 1;
    public const long StepTicks = StepMinutes * TimeSpan.TicksPerMinute;

    public static long ArrivalAt(Visit visit, int step) => visit.RequestedArrival.UtcTicks + (step * StepTicks);
}

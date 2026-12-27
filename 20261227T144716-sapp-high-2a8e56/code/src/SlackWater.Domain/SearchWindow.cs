namespace SlackWater.Domain;

/// <summary>The arrivals a ship may be offered: every 5 minutes for 48 hours, both ends included.</summary>
internal static class SearchWindow
{
    public const int StepMinutes = 5;
    public const int StepCount = (PlanningHorizon.Hours * 60 / StepMinutes) + 1;
    public const long StepTicks = StepMinutes * TimeSpan.TicksPerMinute;

    public static long ArrivalAt(Visit visit, int step) => visit.RequestedArrival.UtcTicks + (step * StepTicks);

    public static DateTimeOffset ToTime(long ticks) => new(ticks, TimeSpan.Zero);
}

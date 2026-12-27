namespace SlackWater.Domain.Planning;

/// <summary>The arrivals a suggestion or a day plan may use: 5-minute steps over 48 hours, both ends included.</summary>
public static class ArrivalGrid
{
    private const int Hours = 48;

    internal const int StepMinutes = 5;
    internal const int Count = (Hours * 60 / StepMinutes) + 1;
    internal const long StepTicks = StepMinutes * TimeSpan.TicksPerMinute;

    /// <summary>How long after the requested arrival a ship may still be planned.</summary>
    public static readonly TimeSpan Span = TimeSpan.FromHours(Hours);

    internal static DateTimeOffset Arrival(Visit visit, int step) =>
        visit.RequestedArrival.AddTicks(step * StepTicks);
}

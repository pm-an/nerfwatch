namespace SlackWater.Domain;

/// <summary>The arrivals that a suggestion and a day plan may choose from.</summary>
public static class SlotGrid
{
    public static readonly TimeSpan LongestWait = TimeSpan.FromHours(LongestWaitHours);

    internal const int StepMinutes = 5;
    internal const int StepCount = (LongestWaitHours * 60 / StepMinutes) + 1;

    internal const long StepTicks = StepMinutes * TimeSpan.TicksPerMinute;

    private const int LongestWaitHours = 48;

    internal static long ArrivalAt(DateTimeOffset requested, int step) => requested.UtcTicks + (step * StepTicks);

    internal static DateTimeOffset ToMoment(long arrival) => new(arrival, TimeSpan.Zero);
}

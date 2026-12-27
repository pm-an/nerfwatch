namespace SlackWater.Domain;

/// <summary>The arrivals a proposal may use: every 5 minutes from the requested arrival, up to and including 48 hours.</summary>
public static class ArrivalSteps
{
    public static readonly TimeSpan Window = TimeSpan.FromHours(48);
    private static readonly TimeSpan Step = TimeSpan.FromMinutes(5);

    internal static IEnumerable<DateTimeOffset> From(DateTimeOffset requested)
    {
        var first = requested.ToUniversalTime();
        var room = Math.Min(Window.Ticks, (DateTimeOffset.MaxValue - first).Ticks);
        return Enumerable.Range(0, (int)(room / Step.Ticks) + 1).Select(step => first + (step * Step));
    }
}

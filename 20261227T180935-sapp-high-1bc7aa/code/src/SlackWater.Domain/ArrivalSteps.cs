namespace SlackWater.Domain;

/// <summary>The arrivals that may be proposed for a call: every 5 minutes for 48 hours, both ends included.</summary>
internal static class ArrivalSteps
{
    public const int Count = (48 * 60 / 5) + 1;

    public static readonly TimeSpan Length = TimeSpan.FromMinutes(5);

    public static IEnumerable<DateTimeOffset> From(DateTimeOffset requested)
    {
        var last = DateTimeOffset.MaxValue.UtcTicks;
        for (var step = 0; step < Count && requested.UtcTicks <= last - (step * Length.Ticks); step++)
        {
            yield return new DateTimeOffset(requested.UtcTicks + (step * Length.Ticks), TimeSpan.Zero);
        }
    }
}

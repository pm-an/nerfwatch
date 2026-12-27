namespace SlackWater.Application.Data;

public sealed record TimeWindow(DateTimeOffset From, DateTimeOffset To)
{
    /// <summary>A window from the earliest to the latest moment, widened, that stays within the calendar.</summary>
    public static TimeWindow Around(IEnumerable<(DateTimeOffset Start, TimeSpan Length)> spans, TimeSpan margin)
    {
        var all = spans.ToList();
        return new(
            Shift(all.Min(span => span.Start), -margin),
            all.Max(span => Shift(span.Start, span.Length + margin)));
    }

    private static DateTimeOffset Shift(DateTimeOffset time, TimeSpan by) =>
        new(Math.Clamp(time.UtcTicks + by.Ticks, 0, DateTimeOffset.MaxValue.UtcTicks), TimeSpan.Zero);
}

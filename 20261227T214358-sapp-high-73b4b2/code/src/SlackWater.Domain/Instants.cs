namespace SlackWater.Domain;

public static class Instants
{
    /// <summary>Adds without overflowing: a request may name any moment the calendar can hold.</summary>
    public static DateTimeOffset Add(DateTimeOffset at, TimeSpan duration)
    {
        var ticks = Math.Clamp(at.UtcTicks + duration.Ticks, DateTimeOffset.MinValue.Ticks, DateTimeOffset.MaxValue.Ticks);
        return new DateTimeOffset(ticks, TimeSpan.Zero);
    }
}

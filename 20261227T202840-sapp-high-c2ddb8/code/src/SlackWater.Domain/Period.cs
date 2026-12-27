namespace SlackWater.Domain;

/// <summary>
/// A span of time in UTC ticks that includes its start and excludes its end.
/// Ticks leave room to look before the first and after the last moment a date can hold.
/// </summary>
public readonly record struct Period(long From, long To)
{
    public static Period Between(DateTimeOffset from, DateTimeOffset to) => new(from.UtcTicks, to.UtcTicks);

    public bool Overlaps(Period other) => From < other.To && other.From < To;
}

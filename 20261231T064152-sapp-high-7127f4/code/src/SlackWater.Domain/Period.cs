namespace SlackWater.Domain;

/// <summary>A stretch of time that includes its start and excludes its end.</summary>
public readonly record struct Period(DateTimeOffset From, DateTimeOffset To)
{
    public bool Overlaps(Period other) => From < other.To && other.From < To;

    public Period Widen(TimeSpan margin) => new(From.Shift(-margin), To.Shift(margin));
}

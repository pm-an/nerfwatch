namespace SlackWater.Domain;

/// <summary>A stretch of time that includes its start and excludes its end.</summary>
public readonly record struct Period(DateTimeOffset From, DateTimeOffset To)
{
    public bool Overlaps(Period other) =>
        (From > other.From ? From : other.From) < (To < other.To ? To : other.To);
}

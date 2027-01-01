namespace SlackWater.Domain;

/// <summary>A span of time that includes its start and excludes its end.</summary>
public readonly record struct Interval(DateTimeOffset From, DateTimeOffset To)
{
    public bool Overlaps(Interval other) => From < other.To && other.From < To;
}

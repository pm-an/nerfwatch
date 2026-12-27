namespace SlackWater.Domain;

/// <summary>A stretch of time that includes its start and excludes its end.</summary>
public readonly record struct Period(DateTimeOffset From, DateTimeOffset To)
{
    public bool Overlaps(Period other)
    {
        var latestStart = From > other.From ? From : other.From;
        var earliestEnd = To < other.To ? To : other.To;
        return latestStart < earliestEnd;
    }
}

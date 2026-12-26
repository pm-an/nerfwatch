namespace SlackWater.Domain;

/// <summary>A waiting call in the search. Each choice holds the berths open at one arrival, earliest arrival first.</summary>
internal sealed class Ship(int index, Berthing[][] choices, long leftOutCost)
{
    public readonly int Index = index;
    public readonly Berthing[][] Choices = choices;
    public readonly long LeftOutCost = leftOutCost;
    public readonly long LowestCost = choices.Length > 0 ? choices[0][0].Cost : leftOutCost;
    public readonly long ShortestTransit = choices.Select(choice => choice[0].Arrival - choice[0].InboundFrom).DefaultIfEmpty().Min();
    public readonly long ShortestTurnaround = choices.Select(choice => choice[0].Turnaround).DefaultIfEmpty().Min();
    private readonly long[] arrivals = [.. choices.Select(choice => choice[0].Arrival)];

    public int FirstChoiceFrom(long arrival)
    {
        var match = Array.BinarySearch(arrivals, arrival);
        return match >= 0 ? match : ~match;
    }
}

namespace SlackWater.Domain;

/// <summary>The arrivals that a suggestion or a day plan may choose from, counted from the requested arrival.</summary>
public static class SearchGrid
{
    public static readonly TimeSpan Step = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan Horizon = TimeSpan.FromHours(48);

    internal static readonly int StepCount = (int)(Horizon / Step) + 1;

    /// <summary>From the first arrival the search may choose to the end of the stay after the last one.</summary>
    public static Period StaysOf(Visit visit) => new(visit.RequestedArrival, visit.RequestedArrival.Shift(Horizon + visit.Stay));

    internal static DateTimeOffset ArrivalAt(Visit visit, int step) => visit.RequestedArrival.Shift(step * Step);
}

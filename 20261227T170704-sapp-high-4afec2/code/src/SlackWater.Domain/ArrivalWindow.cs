namespace SlackWater.Domain;

/// <summary>The arrivals a planner may offer: the requested one and every step after it, both ends included.</summary>
public static class ArrivalWindow
{
    public static readonly TimeSpan Step = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan Length = TimeSpan.FromHours(48);

    internal static readonly int Steps = (int)(Length / Step) + 1;

    internal static long ArrivalAt(Visit visit, int step) => visit.RequestedArrival.UtcTicks + (step * Step.Ticks);

    internal static IOrderedEnumerable<Berth> InOrderOfChoice(IEnumerable<Berth> berths) =>
        berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal);
}

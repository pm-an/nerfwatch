namespace SlackWater.Domain;

internal static class BerthOrder
{
    /// <summary>Shortest first, then the lowest code.</summary>
    public static Berth[] InOrderOfChoice(this IEnumerable<Berth> berths) =>
        [.. berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
}

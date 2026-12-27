namespace SlackWater.Domain.Planning;

internal static class BerthPreference
{
    /// <summary>The shortest berth first, then the lowest code, so that long berths stay free for long ships.</summary>
    public static Berth[] InOrder(IEnumerable<Berth> berths) =>
        [.. berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
}

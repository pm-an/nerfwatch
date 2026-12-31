namespace SlackWater.Domain;

public static class HarbourStates
{
    /// <summary>The harbour as it will be with these stays, which replace earlier plans of the same calls.</summary>
    public static HarbourState WithStays(this HarbourState state, IReadOnlyList<PlannedStay> stays)
    {
        var replaced = stays.Select(stay => stay.CallId).ToHashSet();
        return state with { PlannedStays = [.. state.PlannedStays.Where(stay => !replaced.Contains(stay.CallId)), .. stays] };
    }

    /// <summary>The order in which equally good berths are taken: the shortest first, then the lowest code.</summary>
    internal static Berth[] BerthsByPreference(this HarbourState state) =>
        [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
}

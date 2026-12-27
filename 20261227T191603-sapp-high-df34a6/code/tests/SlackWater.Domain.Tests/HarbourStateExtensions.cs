namespace SlackWater.Domain.Tests;

internal static class HarbourStateExtensions
{
    public static HarbourState With(this HarbourState state, params IReadOnlyList<PlannedStay> stays) =>
        state with { PlannedStays = [.. state.PlannedStays, .. stays] };
}

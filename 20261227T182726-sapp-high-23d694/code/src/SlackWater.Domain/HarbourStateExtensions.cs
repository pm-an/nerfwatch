namespace SlackWater.Domain;

public static class HarbourStateExtensions
{
    /// <summary>The harbour with these stays in place. A stay replaces the one its call already had.</summary>
    public static HarbourState WithStays(this HarbourState state, IReadOnlyCollection<PlannedStay> stays)
    {
        var moved = stays.Select(stay => stay.CallId).ToHashSet();
        return state with { PlannedStays = [.. state.PlannedStays.Where(stay => !moved.Contains(stay.CallId)), .. stays] };
    }

    /// <summary>The planned stays with a transit that overlaps the closure.</summary>
    public static IReadOnlyList<PlannedStay> StaysHitBy(this HarbourState state, Closure closure)
    {
        var harbour = new Harbour(state);
        var closed = Period.Of(closure);
        return [.. state.PlannedStays.Where(stay => harbour.TimesOf(stay.Arrival.UtcTicks, stay.Stay).MovesDuring(closed))];
    }
}

namespace SlackWater.Domain;

public static class ClosureImpact
{
    /// <summary>The planned stays with a transit that overlaps the closure.</summary>
    public static IReadOnlyList<PlannedStay> AffectedStays(HarbourState state, Closure closure)
    {
        var harbour = new Harbour(state);
        var closed = new Period(closure.From.UtcTicks, closure.To.UtcTicks);
        return [.. state.PlannedStays.Where(stay => harbour.TimesOf(stay.Arrival.UtcTicks, stay.Stay).TransitOverlaps(closed))];
    }
}

namespace SlackWater.Domain;

/// <summary>What a change to the harbour as a whole does to its stays.</summary>
public static class HarbourChanges
{
    /// <summary>Codes broken by any of the added stays, each once, with all of them in place.</summary>
    public static IReadOnlyList<string> CheckAll(
        this IVisitPlanner planner, HarbourState state, IReadOnlyList<(Visit Visit, PlannedStay Stay)> added)
    {
        ArgumentNullException.ThrowIfNull(planner);
        var moved = added.Select(entry => entry.Stay.CallId).ToHashSet();
        var complete = state with
        {
            PlannedStays =
            [
                .. state.PlannedStays.Where(stay => !moved.Contains(stay.CallId)),
                .. added.Select(entry => entry.Stay),
            ],
        };
        return
        [
            .. added.SelectMany(entry => planner.Check(complete, entry.Visit, entry.Stay.BerthCode, entry.Stay.Arrival))
                .Distinct(),
        ];
    }

    /// <summary>The planned stays with a transit that the closure overlaps.</summary>
    public static IReadOnlyList<PlannedStay> StaysHitBy(HarbourState state, Closure closure)
    {
        var harbour = new Harbour(state);
        var period = Period.Of(closure);
        return
        [
            .. state.PlannedStays.Where(stay => harbour.TimesOf(stay.Arrival.UtcTicks, stay.Stay).TransitsOverlap(period)),
        ];
    }
}

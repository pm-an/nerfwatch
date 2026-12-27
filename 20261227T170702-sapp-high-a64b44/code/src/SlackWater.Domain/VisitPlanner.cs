namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideCurve(tides).HeightAt(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        ArgumentNullException.ThrowIfNull(state);
        var berth = state.Berths.FirstOrDefault(berth => berth.Code == berthCode)
            ?? throw new ArgumentException($"The harbour has no berth {berthCode}.", nameof(berthCode));
        var book = new HarbourRuleBook(state);
        return [.. book.BrokenRules(book.Place(visit, arrival.UtcTicks), berth)];
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(visit);
        var book = new HarbourRuleBook(state);
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            var placed = book.Place(visit, ArrivalSteps.ArrivalAt(visit, step));
            var berth = book.ChannelAllows(placed) ? Array.Find(book.BerthsByPreference, berth => book.BerthAllows(placed, berth)) : null;
            if (berth is not null)
            {
                return new Slot(berth.Code, new DateTimeOffset(placed.Arrival, TimeSpan.Zero));
            }
        }

        return null;
    }
}

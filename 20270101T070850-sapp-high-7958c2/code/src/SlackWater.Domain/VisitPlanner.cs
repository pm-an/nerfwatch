namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideCurve(tides).HeightAt(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var berth = state.Berths.FirstOrDefault(candidate => candidate.Code == berthCode)
            ?? throw new ArgumentException($"The harbour has no berth {berthCode}.", nameof(berthCode));
        return new Harbour(state).Violations(visit, berth, arrival.UtcTicks);
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        for (var step = 0; step < ArrivalGrid.StepCount; step++)
        {
            var arrival = ArrivalGrid.ArrivalAt(visit, step);
            if (harbour.ValidBerths(visit, arrival).FirstOrDefault() is { } berth)
            {
                return new Slot(berth.Code, new DateTimeOffset(arrival, TimeSpan.Zero));
            }
        }

        return null;
    }
}

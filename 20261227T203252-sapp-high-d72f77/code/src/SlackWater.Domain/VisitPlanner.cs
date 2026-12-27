namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideCurve(tides).HeightAt(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var berth = state.Berths.Single(candidate => candidate.Code == berthCode);
        var at = arrival.UtcTicks;
        return new Harbour(state).Around(visit, at, at).At(at).At(berth).ToCodes();
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var requested = visit.RequestedArrival.UtcTicks;
        var surroundings = new Harbour(state).Around(visit, requested, requested + ArrivalGrid.Horizon.Ticks);
        var berths = state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal).ToArray();
        for (var step = 0; step <= ArrivalGrid.LastStep; step++)
        {
            var arrival = requested + (step * ArrivalGrid.StepTicks);
            var assessment = surroundings.At(arrival);
            var fits = assessment.AnyBerth == Violations.None
                ? Array.Find(berths, berth => assessment.At(berth) == Violations.None)
                : null;
            if (fits is not null)
            {
                return new Slot(fits.Code, new DateTimeOffset(arrival, TimeSpan.Zero));
            }
        }

        return null;
    }
}

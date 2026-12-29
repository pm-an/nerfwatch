namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) =>
        new TideCurve(tides).HeightAt(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var berth = state.Berths.Single(candidate => candidate.Code == berthCode);
        var harbour = new Harbour(state);
        return harbour.BrokenRules(visit, berth, harbour.Approach(visit, arrival.UtcTicks));
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        var berths = state.Berths
            .OrderBy(berth => berth.Length)
            .ThenBy(berth => berth.Code, StringComparer.Ordinal)
            .ToArray();
        for (var step = 0; step <= ArrivalSteps.Last; step++)
        {
            var arrival = ArrivalSteps.ArrivalAt(visit, step);
            var approach = harbour.Approach(visit, arrival);
            var berth = berths.FirstOrDefault(candidate => harbour.BrokenRules(visit, candidate, approach).Count == 0);
            if (berth is not null)
            {
                return new Slot(berth.Code, new DateTimeOffset(arrival, TimeSpan.Zero));
            }
        }

        return null;
    }
}

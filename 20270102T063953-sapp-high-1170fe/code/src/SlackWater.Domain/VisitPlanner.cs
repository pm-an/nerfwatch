namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideCurve(tides).Height(at);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var berth = state.Berths.Single(candidate => candidate.Code == berthCode);
        return [.. new Harbour(state).Arrive(visit, arrival).Violations(berth)];
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        var berths = state.Berths.InOrderOfChoice();
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            var arrival = ArrivalSteps.At(visit.RequestedArrival, step);
            var check = harbour.Arrive(visit, arrival);
            if (Array.Find(berths, check.Fits) is { } berth)
            {
                return new Slot(berth.Code, arrival);
            }
        }

        return null;
    }
}

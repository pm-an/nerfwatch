namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) =>
        new TideTable(tides).Height(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        ArgumentNullException.ThrowIfNull(state);
        var harbour = new Harbour(state);
        var berth = harbour.Berths.Single(candidate => candidate.Code == berthCode);
        return harbour.Violations(visit, berth, arrival.UtcTicks);
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(visit);
        var harbour = new Harbour(state);
        var requested = visit.RequestedArrival.UtcTicks;
        for (var step = 0; step < ArrivalSteps.CountFrom(requested); step++)
        {
            var arrival = requested + (step * ArrivalSteps.Ticks);
            var berth = harbour.Berths.FirstOrDefault(candidate => harbour.Violations(visit, candidate, arrival).Count == 0);
            if (berth is not null)
            {
                return new Slot(berth.Code, ArrivalSteps.At(requested, step));
            }
        }

        return null;
    }
}

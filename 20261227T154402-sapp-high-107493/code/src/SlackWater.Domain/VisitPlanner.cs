using SlackWater.Domain.Planning;

namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) =>
        new TideCurve(tides).HeightAt(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var harbour = new Harbour(state);
        return harbour.Check(visit, harbour.BerthWithCode(berthCode), arrival.UtcTicks);
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        for (var step = 0; step < ArrivalGrid.Count; step++)
        {
            var arrival = visit.RequestedArrival.UtcTicks + (step * ArrivalGrid.StepTicks);
            var berth = harbour.Berths.FirstOrDefault(candidate => harbour.Check(visit, candidate, arrival).Count == 0);
            if (berth is not null)
            {
                return new Slot(berth.Code, ArrivalGrid.Arrival(visit, step));
            }
        }

        return null;
    }
}

namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideCurve(tides).HeightAt(at);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var harbour = new Harbour(state);
        return harbour.Check(visit, harbour.Berths.First(berth => berth.Code == berthCode), arrival);
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        var berths = harbour.Berths.Where(berth => Harbour.Fits(berth, visit)).ToArray();
        for (var step = 0; step < ArrivalGrid.Count; step++)
        {
            var arrival = ArrivalGrid.At(visit.RequestedArrival, step);
            var free = berths.FirstOrDefault(berth => harbour.Check(visit, berth, arrival).Count == 0);
            if (free is not null)
            {
                return new Slot(free.Code, arrival);
            }
        }

        return null;
    }
}

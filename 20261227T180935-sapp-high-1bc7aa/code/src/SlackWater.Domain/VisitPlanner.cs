namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at)
    {
        var curve = new TideCurve(tides);
        return curve.Covers(new Interval(at.UtcTicks, at.UtcTicks)) ? curve.HeightAt(at.UtcTicks) : null;
    }

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var berth = state.Berths.First(candidate => candidate.Code == berthCode);
        var harbour = new Harbour(state);
        return harbour.Check(visit, harbour.NeighboursOf(visit.CallId), arrival).Violations(berth);
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        var neighbours = harbour.NeighboursOf(visit.CallId);
        Berth[] berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
        foreach (var arrival in ArrivalSteps.From(visit.RequestedArrival))
        {
            var check = harbour.Check(visit, neighbours, arrival);
            if (Array.Find(berths, check.Allows) is { } berth)
            {
                return new Slot(berth.Code, arrival);
            }
        }

        return null;
    }
}

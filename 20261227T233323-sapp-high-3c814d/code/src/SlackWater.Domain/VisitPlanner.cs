namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideTable(tides).HeightAt(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var harbour = new HarbourModel(state);
        return [.. harbour.Violations(visit, harbour.Berth(berthCode), arrival.UtcTicks)];
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new HarbourModel(state);
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            var arrival = ArrivalSteps.Ticks(visit.RequestedArrival, step);
            if (arrival > DateTimeOffset.MaxValue.UtcTicks)
            {
                break;
            }

            var berth = harbour.Berths.FirstOrDefault(berth => !harbour.Violations(visit, berth, arrival).Any());
            if (berth is not null)
            {
                return new Slot(berth.Code, new DateTimeOffset(arrival, TimeSpan.Zero));
            }
        }

        return null;
    }
}

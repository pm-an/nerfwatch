namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideTable(tides).Height(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var harbour = new HarbourModel(state);
        var berth = harbour.Berths.Single(candidate => candidate.Code == berthCode);
        var approach = harbour.Approach(visit, arrival.UtcTicks);
        return harbour.Check(approach, berth).ToCodes();
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new HarbourModel(state);
        for (var step = 0; step <= PlanningGrid.LastStep; step++)
        {
            var arrival = visit.RequestedArrival.UtcTicks + (step * PlanningGrid.StepTicks);
            var approach = harbour.Approach(visit, arrival);
            var berth = harbour.Berths.FirstOrDefault(candidate => harbour.Check(approach, candidate) == Broken.None);
            if (berth is not null)
            {
                return new Slot(berth.Code, visit.RequestedArrival.AddMinutes(step * PlanningGrid.StepMinutes));
            }
        }

        return null;
    }
}

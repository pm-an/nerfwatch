namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at)
    {
        var table = new TideTable(tides);
        return table.Covers(at.UtcTicks, at.UtcTicks) ? table.HeightAt(at.UtcTicks) : null;
    }

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var harbour = new Harbour(state);
        var berth = harbour.Berths.Single(candidate => candidate.Code == berthCode);
        var passage = harbour.PassageOf(visit, arrival.UtcTicks);
        return (harbour.CheckPassage(visit, passage) | harbour.CheckBerth(visit, passage, berth)).ToCodes();
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            var arrival = ArrivalSteps.ArrivalAt(visit, step);
            var passage = harbour.PassageOf(visit, arrival);
            if (harbour.CheckPassage(visit, passage) != Violations.None)
            {
                continue;
            }

            var berth = harbour.Berths.FirstOrDefault(candidate => harbour.CheckBerth(visit, passage, candidate) == Violations.None);
            if (berth is not null)
            {
                return new Slot(berth.Code, new DateTimeOffset(arrival, TimeSpan.Zero));
            }
        }

        return null;
    }
}

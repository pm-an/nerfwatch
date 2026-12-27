namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideCurve(tides).HeightAt(at);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var berth = state.Berths.First(candidate => candidate.Code == berthCode);
        return [.. new Harbour(state).Check(visit, arrival).Violations(berth)];
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        foreach (var arrival in ArrivalSearch.ArrivalsToTry(visit))
        {
            var check = harbour.Check(visit, arrival);
            if (harbour.BerthsByPreference.FirstOrDefault(check.Allows) is { } berth)
            {
                return new Slot(berth.Code, arrival);
            }
        }

        return null;
    }
}

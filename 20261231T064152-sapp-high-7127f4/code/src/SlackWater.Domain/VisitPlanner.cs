namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideCurve(tides).HeightAt(at);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var berth = state.Berths.FirstOrDefault(candidate => candidate.Code == berthCode)
            ?? throw new ArgumentException($"The harbour has no berth {berthCode}.", nameof(berthCode));
        var checks = new HarbourChecks(state);
        var passage = checks.PassageOf(visit, arrival);
        return [.. checks.BrokenByTime(visit, passage), .. checks.BrokenByBerth(visit, passage, berth)];
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var checks = new HarbourChecks(state);
        var berths = state.BerthsByPreference();

        for (var step = 0; step < SearchGrid.StepCount; step++)
        {
            var arrival = SearchGrid.ArrivalAt(visit, step);
            var passage = checks.PassageOf(visit, arrival);
            if (checks.BrokenByTime(visit, passage).Any())
            {
                continue;
            }

            var berth = Array.Find(berths, candidate => !checks.BrokenByBerth(visit, passage, candidate).Any());
            if (berth is not null)
            {
                return new Slot(berth.Code, arrival);
            }
        }

        return null;
    }
}

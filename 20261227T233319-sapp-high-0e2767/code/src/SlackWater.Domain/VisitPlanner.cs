namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideCurve(tides).HeightAt(at);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var berth = state.Berths.FirstOrDefault(candidate => candidate.Code == berthCode)
            ?? throw new ArgumentException($"The harbour has no berth {berthCode}.", nameof(berthCode));
        var check = new HarbourCheck(state).At(visit, arrival);
        return [.. check.ChannelViolations(), .. check.BerthViolations(berth)];
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new HarbourCheck(state);
        var berths = state.Berths
            .OrderBy(berth => berth.Length)
            .ThenBy(berth => berth.Code, StringComparer.Ordinal)
            .ToArray();
        for (var step = 0; step < ArrivalGrid.Count; step++)
        {
            var arrival = ArrivalGrid.Arrival(visit, step);
            var check = harbour.At(visit, arrival);
            if (!check.ChannelViolations().Any()
                && Array.Find(berths, berth => !check.BerthViolations(berth).Any()) is { } free)
            {
                return new Slot(free.Code, arrival);
            }
        }

        return null;
    }
}

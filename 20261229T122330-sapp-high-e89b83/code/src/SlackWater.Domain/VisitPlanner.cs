namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideTable(tides).HeightAt(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var berth = state.Berths.FirstOrDefault(candidate => candidate.Code == berthCode)
            ?? throw new ArgumentException($"The harbour has no berth {berthCode}.", nameof(berthCode));
        var harbour = new Harbour(state);
        return [.. harbour.BrokenRules(visit, berth, harbour.TimesOf(arrival.UtcTicks, visit.Stay))];
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            var times = harbour.TimesOf(ArrivalSteps.Ticks(visit, step), visit.Stay);
            if (harbour.BrokenChannelRules(visit, times).Any())
            {
                continue;
            }

            var berth = harbour.BerthsByPreference.FirstOrDefault(berth => !harbour.BrokenBerthRules(visit, berth, times).Any());
            if (berth is not null)
            {
                return new Slot(berth.Code, ArrivalSteps.Arrival(visit, step));
            }
        }

        return null;
    }
}

using SlackWater.Domain.Planning;

namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideCurve(tides).HeightAt(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var berth = state.Berths.FirstOrDefault(candidate => candidate.Code == berthCode)
            ?? throw new ArgumentException($"The harbour has no berth {berthCode}.", nameof(berthCode));
        var harbour = new Harbour(state);
        return [.. harbour.FairwayViolations(visit, arrival.UtcTicks), .. harbour.BerthViolations(visit, berth, arrival.UtcTicks)];
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        var berths = BerthPreference.InOrder(state.Berths);
        for (var step = 0; step < PlanningGrid.StepCount; step++)
        {
            var arrival = PlanningGrid.ArrivalAt(visit, step);
            if (harbour.FairwayViolations(visit, arrival).Any())
            {
                continue;
            }

            var berth = Array.Find(berths, candidate => !harbour.BerthViolations(visit, candidate, arrival).Any());
            if (berth is not null)
            {
                return new Slot(berth.Code, new DateTimeOffset(arrival, TimeSpan.Zero));
            }
        }

        return null;
    }
}

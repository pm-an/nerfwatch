using SlackWater.Domain.Planning;

namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at)
    {
        var curve = new TideCurve(tides);
        return curve.Covers(at.UtcTicks, at.UtcTicks) ? curve.HeightAt(at.UtcTicks) : null;
    }

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var harbour = new Harbour(state);
        var berth = harbour.Berths.FirstOrDefault(candidate => candidate.Code == berthCode)
            ?? throw new ArgumentException($"There is no berth '{berthCode}'.", nameof(berthCode));
        var check = harbour.At(visit, arrival.UtcTicks);
        return (check.Violations | harbour.AtBerth(check, visit, berth)).ToCodes();
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            var check = harbour.At(visit, ArrivalSteps.Arrival(visit, step));
            if (check.Violations != Violations.None)
            {
                continue;
            }

            foreach (var berth in harbour.Berths)
            {
                if (harbour.AtBerth(check, visit, berth) == Violations.None)
                {
                    return new Slot(berth.Code, new DateTimeOffset(check.Arrival, TimeSpan.Zero));
                }
            }
        }

        return null;
    }
}

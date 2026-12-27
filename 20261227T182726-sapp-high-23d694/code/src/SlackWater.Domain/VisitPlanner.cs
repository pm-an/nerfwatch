namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideCurve(tides).HeightAt(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var harbour = new Harbour(state);
        var berth = harbour.Berths.FirstOrDefault(berth => berth.Code == berthCode)
            ?? throw new ArgumentException($"The harbour has no berth {berthCode}.", nameof(berthCode));
        return harbour.BrokenRules(visit, berth, harbour.TimesOf(arrival.UtcTicks, visit.Stay));
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        for (var step = 0; step < SlotGrid.StepCount; step++)
        {
            var arrival = SlotGrid.ArrivalAt(visit.RequestedArrival, step);
            foreach (var berth in harbour.FittingBerths(visit, harbour.TimesOf(arrival, visit.Stay)))
            {
                return new Slot(harbour.Berths[berth].Code, SlotGrid.ToMoment(arrival));
            }
        }

        return null;
    }
}

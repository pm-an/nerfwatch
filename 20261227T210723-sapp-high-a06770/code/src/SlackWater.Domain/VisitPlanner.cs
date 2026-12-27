namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideTable(tides).HeightAt(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var harbour = new Harbour(state);
        var times = harbour.TimesOf(arrival.UtcTicks, visit.Stay);
        var codes = new List<string>();
        harbour.AddChannelViolations(visit, times, codes);
        harbour.AddBerthViolations(visit, times, harbour.Berths.First(berth => berth.Code == berthCode), codes);
        return codes;
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        var requested = visit.RequestedArrival.UtcTicks;
        var codes = new List<string>();
        for (var step = 0; step < SuggestionWindow.StepCount(requested); step++)
        {
            var arrival = requested + (step * SuggestionWindow.StepTicks);
            var times = harbour.TimesOf(arrival, visit.Stay);
            codes.Clear();
            harbour.AddChannelViolations(visit, times, codes);
            if (codes.Count > 0)
            {
                continue;
            }

            foreach (var berth in harbour.Berths)
            {
                codes.Clear();
                harbour.AddBerthViolations(visit, times, berth, codes);
                if (codes.Count == 0)
                {
                    return new Slot(berth.Code, new DateTimeOffset(arrival, TimeSpan.Zero));
                }
            }
        }

        return null;
    }
}

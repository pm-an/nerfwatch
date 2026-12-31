namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    /// <summary>The distance between the arrivals a suggestion tries.</summary>
    public static readonly TimeSpan Step = TimeSpan.FromMinutes(5);

    /// <summary>How long after the requested arrival a suggestion still looks.</summary>
    public static readonly TimeSpan Horizon = TimeSpan.FromHours(48);

    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideCurve(tides).HeightAt(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var harbour = new HarbourModel(state);
        var berth = harbour.Berths.FirstOrDefault(berth => berth.Code == berthCode)
            ?? throw new ArgumentException($"The harbour has no berth {berthCode}.", nameof(berthCode));
        return harbour.Violations(visit, berth, arrival.UtcTicks);
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new HarbourModel(state);
        var first = visit.RequestedArrival.UtcTicks;
        var last = Math.Min(first + Horizon.Ticks, DateTimeOffset.MaxValue.UtcTicks);
        for (var arrival = first; arrival <= last; arrival += Step.Ticks)
        {
            var berth = harbour.Berths.FirstOrDefault(berth => harbour.Violations(visit, berth, arrival).Count == 0);
            if (berth is not null)
            {
                return new Slot(berth.Code, new DateTimeOffset(arrival, TimeSpan.Zero));
            }
        }

        return null;
    }
}

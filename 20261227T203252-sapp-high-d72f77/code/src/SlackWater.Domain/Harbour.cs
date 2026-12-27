namespace SlackWater.Domain;

/// <summary>A harbour state prepared for judging arrivals. All moments are UTC ticks.</summary>
internal sealed class Harbour
{
    private readonly (PlannedStay Stay, Transits Transits)[] stays;

    public Harbour(HarbourState state)
    {
        Tides = new TideCurve(state.Tides);
        Timetable = new Timetable(state.Rules);
        Closures = [.. state.Closures.Select(closure => new Span(closure.From.UtcTicks, closure.To.UtcTicks))];
        stays =
        [
            .. state.PlannedStays.Select(stay =>
                (stay, Transits.Of(stay.Arrival.UtcTicks, stay.Stay.Ticks, Timetable.At(stay.Arrival).Transit.Ticks))),
        ];
    }

    public TideCurve Tides { get; }

    public Timetable Timetable { get; }

    public IReadOnlyList<Span> Closures { get; }

    public HarbourRules RulesAt(long arrival) =>
        Timetable.At(new DateTimeOffset(Math.Clamp(arrival, 0, DateTime.MaxValue.Ticks), TimeSpan.Zero));

    /// <summary>What matters to one visit that arrives somewhere between the two moments.</summary>
    public VisitSurroundings Around(Visit visit, long firstArrival, long lastArrival)
    {
        var margin = Timetable.LongestTransit.Ticks + Timetable.LongestTurnaround.Ticks;
        var reachable = new Span(firstArrival - margin, lastArrival + visit.Stay.Ticks + margin);
        var near = stays.Where(other =>
            other.Stay.CallId != visit.CallId
            && reachable.Overlaps(new Span(other.Transits.Inbound.Start - margin, other.Transits.Outbound.End + margin)));
        return new VisitSurroundings(this, visit, [.. near]);
    }
}

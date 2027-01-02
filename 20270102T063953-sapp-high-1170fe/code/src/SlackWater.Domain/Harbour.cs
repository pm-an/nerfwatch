namespace SlackWater.Domain;

/// <summary>A harbour state prepared for many checks.</summary>
internal sealed class Harbour
{
    private readonly record struct Traffic(Guid CallId, string BerthCode, VisitTimes Times);

    private readonly TideCurve tides;
    private readonly RuleBook rules;
    private readonly Period[] closures;
    private readonly Traffic[] traffic;

    public Harbour(HarbourState state)
    {
        tides = new TideCurve(state.Tides);
        rules = new RuleBook(state.Rules);
        closures = [.. state.Closures.Select(closure => new Period(closure.From, closure.To))];
        traffic = [.. state.PlannedStays.Select(stay =>
            new Traffic(stay.CallId, stay.BerthCode, rules.TimesOf(stay.Arrival, stay.Stay)))];
    }

    public HarbourRules RulesAt(DateTimeOffset arrival) => rules.At(arrival);

    public ArrivalCheck Arrive(Visit visit, DateTimeOffset arrival)
    {
        var inForce = rules.At(arrival);
        var times = VisitTimes.Of(arrival, visit.Stay, inForce.Transit);
        return new ArrivalCheck(this, visit, inForce, times, TidesDuring(times));
    }

    public bool IsClosedFor(VisitTimes times) => Array.Exists(closures, times.PassesDuring);

    public bool IsChannelBusy(Guid callId, VisitTimes times) =>
        Array.Exists(traffic, other => other.CallId != callId && other.Times.SharesChannelWith(times));

    public bool IsOccupied(Guid callId, string berthCode, Period stay, TimeSpan turnaround)
    {
        var claimed = new Period(stay.From.Shift(-turnaround), stay.To.Shift(turnaround));
        return Array.Exists(traffic, other =>
            other.CallId != callId && other.BerthCode == berthCode && other.Times.Stay.Overlaps(claimed));
    }

    private VisitTides? TidesDuring(VisitTimes times) =>
        tides.Lowest(times.Entry) is { } entry && tides.Lowest(times.Stay) is { } stay && tides.Lowest(times.Exit) is { } exit
            ? new VisitTides(Math.Min(entry, exit), stay)
            : null;
}

namespace SlackWater.Domain;

/// <summary>A harbour state prepared for checking many visits against it.</summary>
internal sealed class Harbour
{
    private readonly HarbourState state;
    private readonly IReadOnlyList<(PlannedStay Stay, VisitTimes Times)> planned;

    public Harbour(HarbourState state)
    {
        this.state = state;
        Tide = new TideCurve(state.Tides);
        BerthsByPreference = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
        planned = [.. state.PlannedStays.Select(stay => (stay, VisitTimes.For(stay, state.Rules)))];
    }

    public TideCurve Tide { get; }

    /// <summary>Shortest first, then the lowest code.</summary>
    public IReadOnlyList<Berth> BerthsByPreference { get; }

    public IReadOnlyList<Closure> Closures => state.Closures;

    public VisitCheck Check(Visit visit, DateTimeOffset arrival) =>
        new(this, visit, arrival, state.Rules.InForceAt(arrival));

    public IEnumerable<(PlannedStay Stay, VisitTimes Times)> OtherStays(Guid callId) =>
        planned.Where(other => other.Stay.CallId != callId);
}

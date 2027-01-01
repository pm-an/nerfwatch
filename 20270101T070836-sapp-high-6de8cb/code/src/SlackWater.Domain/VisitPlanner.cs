namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public static readonly TimeSpan Step = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan SearchWindow = TimeSpan.FromHours(48);

    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideTable(tides).HeightAt(at);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        ArgumentNullException.ThrowIfNull(state);
        var berth = state.Berths.FirstOrDefault(candidate => candidate.Code == berthCode)
            ?? throw new ArgumentException($"There is no berth {berthCode}.", nameof(berthCode));
        return new Harbour(state).Check(visit, berth, arrival).ToCodes();
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(visit);
        var harbour = new Harbour(state);
        var berths = state.Berths
            .Where(berth => Harbour.CheckFit(visit, berth) == Violations.None)
            .OrderBy(berth => berth.Length)
            .ThenBy(berth => berth.Code, StringComparer.Ordinal)
            .ToArray();
        if (berths.Length == 0)
        {
            return null;
        }

        for (var delay = TimeSpan.Zero; delay <= SearchWindow; delay += Step)
        {
            var arrival = visit.RequestedArrival + delay;
            var berth = Array.Find(berths, candidate => harbour.Check(visit, candidate, arrival) == Violations.None);
            if (berth is not null)
            {
                return new Slot(berth.Code, arrival);
            }
        }

        return null;
    }
}

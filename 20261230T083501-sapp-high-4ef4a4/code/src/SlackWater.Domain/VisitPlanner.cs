namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) =>
        new TideTable(tides).HeightAt(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var berth = state.Berths.FirstOrDefault(candidate => candidate.Code == berthCode)
            ?? throw new ArgumentException($"The harbour has no berth {berthCode}.", nameof(berthCode));
        return new Harbour(state).BrokenRules(visit, berth, arrival.UtcTicks);
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        var berths = SuitableBerths(state, visit);
        var steps = ArrivalSteps.Available(visit.RequestedArrival);
        for (var step = 0; step < steps; step++)
        {
            var arrival = ArrivalSteps.At(visit.RequestedArrival, step);
            var berth = harbour.AllowsTransits(visit, arrival.UtcTicks)
                ? Array.Find(berths, candidate => harbour.AllowsStay(visit, candidate, arrival.UtcTicks))
                : null;
            if (berth is not null)
            {
                return new Slot(berth.Code, arrival);
            }
        }

        return null;
    }

    /// <summary>The berths that suit the ship in the order in which they are preferred.</summary>
    internal static Berth[] SuitableBerths(HarbourState state, Visit visit) =>
    [
        .. state.Berths
            .Where(berth => Harbour.Suits(visit, berth))
            .OrderBy(berth => berth.Length)
            .ThenBy(berth => berth.Code, StringComparer.Ordinal),
    ];
}

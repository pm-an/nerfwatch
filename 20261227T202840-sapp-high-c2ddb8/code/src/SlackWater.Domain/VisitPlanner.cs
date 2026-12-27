namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) =>
        new TideTable(tides).HeightAt(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var berth = state.Berths.FirstOrDefault(berth => berth.Code == berthCode)
            ?? throw new ArgumentException($"The harbour has no berth {berthCode}.", nameof(berthCode));
        var book = new HarbourBook(state, new TideTable(state.Tides), visit);
        var passage = book.PassageAt(arrival);
        return [.. book.ChannelViolations(passage), .. book.BerthViolations(passage, berth)];
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var book = new HarbourBook(state, new TideTable(state.Tides), visit);
        var berths = state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal).ToArray();
        foreach (var arrival in ArrivalSteps.From(visit.RequestedArrival))
        {
            var passage = book.PassageAt(arrival);
            if (!book.ChannelViolations(passage).Any()
                && Array.Find(berths, berth => !book.BerthViolations(passage, berth).Any()) is { } free)
            {
                return new Slot(free.Code, arrival);
            }
        }

        return null;
    }
}

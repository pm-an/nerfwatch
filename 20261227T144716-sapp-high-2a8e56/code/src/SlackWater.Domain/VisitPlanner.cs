namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at)
    {
        var tide = new TideCurve(tides);
        var moment = new Period(at.UtcTicks, at.UtcTicks);
        return tide.Covers(moment) ? tide.HeightAt(at.UtcTicks) : null;
    }

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var berth = state.Berths.FirstOrDefault(candidate => candidate.Code == berthCode)
            ?? throw new ArgumentException($"The harbour has no berth {berthCode}.", nameof(berthCode));
        return [.. BrokenRules(new Harbour(state), visit, berth, arrival.UtcTicks)];
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var harbour = new Harbour(state);
        var berths = state.Berths
            .OrderBy(berth => berth.Length)
            .ThenBy(berth => berth.Code, StringComparer.Ordinal)
            .ToArray();

        for (var step = 0; step < SearchWindow.StepCount; step++)
        {
            var arrival = SearchWindow.ArrivalAt(visit, step);
            var rules = harbour.RulesAt(arrival);
            var passage = Passage.At(arrival, visit.Stay, rules.Transit);
            if (!harbour.AllowsPassage(passage, visit, rules))
            {
                continue;
            }

            var berth = Array.Find(berths, berth => harbour.AllowsStay(berth, passage, visit, rules));
            if (berth is not null)
            {
                return new Slot(berth.Code, SearchWindow.ToTime(arrival));
            }
        }

        return null;
    }

    private static IEnumerable<string> BrokenRules(Harbour harbour, Visit visit, Berth berth, long arrival)
    {
        var rules = harbour.RulesAt(arrival);
        var passage = Passage.At(arrival, visit.Stay, rules.Transit);
        var tideIsKnown = harbour.Tide.Covers(passage.Whole);

        if (!tideIsKnown)
        {
            yield return ViolationCodes.TideUnknown;
        }

        if (!Harbour.IsLongEnough(berth, visit))
        {
            yield return ViolationCodes.BerthLength;
        }

        if (!Harbour.HasPowerFor(berth, visit))
        {
            yield return ViolationCodes.BerthPower;
        }

        if (tideIsKnown && !harbour.IsChannelDeepEnough(passage, visit, rules))
        {
            yield return ViolationCodes.ChannelDepth;
        }

        if (tideIsKnown && !harbour.IsBerthDeepEnough(berth, passage, visit, rules))
        {
            yield return ViolationCodes.BerthDepth;
        }

        if (!harbour.IsBerthFree(berth.Code, passage, visit.CallId, rules))
        {
            yield return ViolationCodes.BerthOccupied;
        }

        if (!harbour.IsChannelFree(passage, visit.CallId))
        {
            yield return ViolationCodes.ChannelBusy;
        }

        if (!harbour.IsOpen(passage))
        {
            yield return ViolationCodes.HarbourClosed;
        }
    }
}

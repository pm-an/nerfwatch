namespace SlackWater.Domain;

public sealed class VisitPlanner : IVisitPlanner
{
    public decimal? TideHeight(IReadOnlyList<TidePoint> tides, DateTimeOffset at) => new TideCurve(tides).HeightAt(at.UtcTicks);

    public IReadOnlyList<string> Check(HarbourState state, Visit visit, string berthCode, DateTimeOffset arrival)
    {
        var berth = state.Berths.FirstOrDefault(candidate => candidate.Code == berthCode)
            ?? throw new ArgumentException($"The harbour has no berth {berthCode}.", nameof(berthCode));
        return [.. BrokenRules(new HarbourWatch(state), visit, berth, arrival.UtcTicks)];
    }

    public Slot? Suggest(HarbourState state, Visit visit)
    {
        var watch = new HarbourWatch(state);
        var berths = ArrivalWindow.InOrderOfChoice(state.Berths).ToArray();
        for (var step = 0; step < ArrivalWindow.Steps; step++)
        {
            var arrival = ArrivalWindow.ArrivalAt(visit, step);
            var berth = Array.Find(berths, candidate => !BrokenRules(watch, visit, candidate, arrival).Any());
            if (berth is not null)
            {
                return new Slot(berth.Code, new DateTimeOffset(arrival, TimeSpan.Zero));
            }
        }

        return null;
    }

    private static IEnumerable<string> BrokenRules(HarbourWatch watch, Visit visit, Berth berth, long arrival)
    {
        var times = watch.TimesOf(visit.Stay, arrival);
        var inForce = watch.RulesAt(arrival);
        var isTideKnown = watch.IsTideKnown(times);
        (string Code, bool Holds)[] rules =
        [
            (ViolationCodes.TideUnknown, isTideKnown),
            (ViolationCodes.BerthLength, HarbourWatch.IsLongEnough(berth, visit)),
            (ViolationCodes.BerthPower, HarbourWatch.HasPowerFor(berth, visit)),
            (ViolationCodes.ChannelDepth, !isTideKnown || watch.IsChannelDeepEnough(visit, times, inForce)),
            (ViolationCodes.BerthDepth,
                !isTideKnown || HarbourWatch.IsBerthDeepEnough(berth, visit, watch.LowestDuringStay(times), inForce)),
            (ViolationCodes.BerthOccupied, watch.IsBerthFree(berth.Code, visit.CallId, times, inForce)),
            (ViolationCodes.ChannelBusy, watch.IsChannelFree(visit.CallId, times)),
            (ViolationCodes.HarbourClosed, watch.IsOpen(times)),
        ];
        return rules.Where(rule => !rule.Holds).Select(rule => rule.Code);
    }
}

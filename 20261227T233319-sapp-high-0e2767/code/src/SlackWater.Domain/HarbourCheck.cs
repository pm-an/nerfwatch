namespace SlackWater.Domain;

/// <summary>Checks arrivals against one harbour state, with the work that all arrivals share done once.</summary>
internal sealed class HarbourCheck
{
    private readonly IReadOnlyList<HarbourRules> _rules;
    private readonly TideCurve _tide;
    private readonly Period[] _closures;
    private readonly OtherStay[] _others;

    public HarbourCheck(HarbourState state)
    {
        _rules = state.Rules;
        _tide = new TideCurve(state.Tides);
        _closures = [.. state.Closures.Select(closure => new Period(closure.From, closure.To))];
        _others = [.. state.PlannedStays.Select(stay => new OtherStay(
            stay.CallId,
            stay.BerthCode,
            VisitTimes.At(stay.Arrival, stay.Stay, state.Rules.InForceAt(stay.Arrival))))];
    }

    public ArrivalCheck At(Visit visit, DateTimeOffset arrival)
    {
        var rules = _rules.InForceAt(arrival);
        return new ArrivalCheck(this, visit, rules, VisitTimes.At(arrival, visit.Stay, rules));
    }

    internal readonly record struct OtherStay(Guid CallId, string BerthCode, VisitTimes Times);

    internal sealed class ArrivalCheck(HarbourCheck harbour, Visit visit, HarbourRules rules, VisitTimes times)
    {
        private readonly bool _tideIsKnown = harbour._tide.LowestDuring(times.Whole) is not null;

        /// <summary>Codes of the broken rules that are the same for every berth.</summary>
        public IEnumerable<string> ChannelViolations()
        {
            if (!_tideIsKnown)
            {
                yield return ViolationCodes.TideUnknown;
            }
            else if (IsTooShallow(times.Entry, rules.ChannelDepth, rules.UnderKeelClearance)
                || IsTooShallow(times.Exit, rules.ChannelDepth, rules.UnderKeelClearance))
            {
                yield return ViolationCodes.ChannelDepth;
            }

            if (harbour._others.Any(other => other.CallId != visit.CallId && times.SharesChannelWith(other.Times)))
            {
                yield return ViolationCodes.ChannelBusy;
            }

            if (harbour._closures.Any(times.UsesChannelDuring))
            {
                yield return ViolationCodes.HarbourClosed;
            }
        }

        /// <summary>Codes of the broken rules that depend on the berth.</summary>
        public IEnumerable<string> BerthViolations(Berth berth)
        {
            if (!BerthFit.IsLongEnough(berth, visit))
            {
                yield return ViolationCodes.BerthLength;
            }

            if (!BerthFit.HasPowerFor(berth, visit))
            {
                yield return ViolationCodes.BerthPower;
            }

            if (_tideIsKnown && IsTooShallow(times.Stay, berth.Depth, rules.BerthClearance))
            {
                yield return ViolationCodes.BerthDepth;
            }

            var withTurnaround = new Period(times.Stay.From - rules.Turnaround, times.Stay.To + rules.Turnaround);
            if (harbour._others.Any(other => other.CallId != visit.CallId
                && other.BerthCode == berth.Code
                && withTurnaround.Overlaps(other.Times.Stay)))
            {
                yield return ViolationCodes.BerthOccupied;
            }
        }

        private bool IsTooShallow(Period period, decimal depth, decimal clearance) =>
            depth + harbour._tide.LowestDuring(period) - clearance < visit.Draught;
    }
}

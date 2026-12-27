namespace SlackWater.Domain.DayPlanning;

/// <summary>
/// A price for every step of time in the channel and at each berth, high where many calls want the same water.
/// The prices come from Lagrangian relaxation: every call takes its cheapest arrival as if it were alone, and each
/// round raises the price of what is taken twice and lowers the price of what is left over.
/// </summary>
internal sealed class ScarcityPrices
{
    private const int Rounds = 600;
    private const int PatienceRounds = 20;
    private const double StepDecay = 0.8;
    private const double Momentum = 0.6;

    /// <summary>The best plan costs less than the first one. This share of it is the level the prices aim for.</summary>
    private const double TargetShare = 0.9;

    private readonly PlannableCall[] _calls;
    private readonly PricedMode[][] _modes;
    private readonly PriceTrack _channel;
    private readonly PriceTrack[] _berths;

    public ScarcityPrices(DayPlanProblem problem, long firstPlanCost)
    {
        _calls = problem.Calls;
        var modes = _calls.SelectMany(call => call.Modes).ToArray();
        var origin = modes.Min(mode => mode.FirstInbound.Start);
        _modes = [.. _calls.Select(call => call.Modes.Select(mode => new PricedMode(mode, origin)).ToArray())];
        var length = _modes.Max(priced => priced.Max(mode => mode.LastPoint)) + ArrivalSteps.Count + 1;
        _channel = new PriceTrack(length);
        _berths = [.. problem.Berths.Select(_ => new PriceTrack(length))];
        Settle(firstPlanCost * TargetShare);
    }

    /// <summary>The price of the channel and berth time that a visit takes when it arrives at a step.</summary>
    public double PriceOf(int call, int mode, int berth, int step)
    {
        var points = _modes[call][mode];
        var channel = _channel.Totals;
        var quay = _berths[berth].Totals;
        return channel[points.InboundEnd + step] - channel[points.InboundStart + step]
            + channel[points.OutboundEnd + step] - channel[points.OutboundStart + step]
            + quay[points.BerthFree + step] - quay[points.InboundEnd + step];
    }

    private IEnumerable<PriceTrack> Tracks => _berths.Prepend(_channel);

    private void Settle(double target)
    {
        var bestBound = double.MinValue;
        var stepSize = 1.0;
        var roundsWithoutGain = 0;
        for (var round = 0; round < Rounds; round++)
        {
            var bound = ChooseCheapestArrivals() - Tracks.Sum(track => track.Totals[^1]);
            roundsWithoutGain++;
            if (bound > bestBound)
            {
                bestBound = bound;
                roundsWithoutGain = 0;
                foreach (var track in Tracks)
                {
                    track.Remember();
                }
            }
            else if (roundsWithoutGain == PatienceRounds)
            {
                stepSize *= StepDecay;
                roundsWithoutGain = 0;
            }

            var slope = Tracks.Sum(track => track.UpdateDirection(Momentum));
            if (slope == 0 || target <= bound)
            {
                break;
            }

            foreach (var track in Tracks)
            {
                track.Move(stepSize * (target - bound) / slope);
            }
        }

        foreach (var track in Tracks)
        {
            track.Recall();
        }
    }

    /// <summary>Lets every call take its cheapest arrival at these prices and returns what they pay together.</summary>
    private double ChooseCheapestArrivals()
    {
        var total = 0.0;
        for (var call = 0; call < _calls.Length; call++)
        {
            total += ChooseCheapestArrival(call);
        }

        return total;
    }

    private double ChooseCheapestArrival(int call)
    {
        double lowest = _calls[call].LeftOutCost;
        var chosen = (Mode: -1, Berth: 0, Step: 0);
        for (var mode = 0; mode < _modes[call].Length; mode++)
        {
            for (var berth = 0; berth < _berths.Length; berth++)
            {
                foreach (var step in _modes[call][mode].OpenSteps[berth])
                {
                    var waiting = _calls[call].CostAt(step);
                    if (waiting >= lowest)
                    {
                        break;
                    }

                    var cost = waiting + PriceOf(call, mode, berth, step);
                    if (cost < lowest)
                    {
                        lowest = cost;
                        chosen = (mode, berth, step);
                    }
                }
            }
        }

        if (chosen.Mode >= 0)
        {
            Use(_modes[call][chosen.Mode], chosen.Berth, chosen.Step);
        }

        return lowest;
    }

    private void Use(PricedMode points, int berth, int step)
    {
        _channel.Use(points.InboundStart + step, points.InboundEnd + step);
        _channel.Use(points.OutboundStart + step, points.OutboundEnd + step);
        _berths[berth].Use(points.InboundEnd + step, points.BerthFree + step);
    }

    /// <summary>The borders of a visit that arrives at step 0, as points in time that lie one step apart.</summary>
    private sealed class PricedMode(ArrivalMode mode, long origin)
    {
        public readonly int InboundStart = PointAt(mode.FirstInbound.Start, origin);
        public readonly int InboundEnd = PointAt(mode.FirstInbound.End, origin);
        public readonly int OutboundStart = PointAt(mode.FirstOutbound.Start, origin);
        public readonly int OutboundEnd = PointAt(mode.FirstOutbound.End, origin);
        public readonly int BerthFree = PointAt(mode.FirstOutbound.Start + mode.Turnaround, origin);
        public readonly int[][] OpenSteps =
            [.. mode.OpenSteps.Select(open => Enumerable.Range(0, ArrivalSteps.Count).Where(step => open[step]).ToArray())];

        public int LastPoint => Math.Max(OutboundEnd, BerthFree);

        private static int PointAt(long moment, long origin) =>
            (int)((moment - origin + ArrivalSteps.TicksPerStep - 1) / ArrivalSteps.TicksPerStep);
    }
}

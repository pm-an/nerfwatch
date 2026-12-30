namespace SlackWater.Domain;

/// <summary>One call prepared for the day plan search, with its times in cells for every possible arrival.</summary>
internal sealed class DayPlanCandidate
{
    public DayPlanCandidate(DayCall call, Berth[] berths, Harbour harbour, CellGrid grid)
    {
        Call = call;
        Berths = berths;
        Steps = ArrivalSteps.Available(call.Visit.RequestedArrival);
        WayInStart = new int[Steps];
        WayInEnd = new int[Steps];
        StayStart = new int[Steps];
        StayEnd = new int[Steps];
        WayOutStart = new int[Steps];
        WayOutEnd = new int[Steps];
        Turnaround = new int[Steps];

        var transits = new bool[Steps];
        for (var step = 0; step < Steps; step++)
        {
            transits[step] = harbour.AllowsTransits(call.Visit, ArrivalAt(step).UtcTicks);
            if (transits[step])
            {
                Measure(step, harbour.Rules, grid);
            }
        }

        NextStep = Array.ConvertAll(
            berths,
            berth => NextAllowed(step => transits[step] && harbour.AllowsStay(call.Visit, berth, ArrivalAt(step).UtcTicks)));
        FirstStep = NextStep.Select(next => next[0]).DefaultIfEmpty(Steps).Min();
    }

    public DayCall Call { get; }

    public Berth[] Berths { get; }

    /// <summary>The number of arrivals to choose from.</summary>
    public int Steps { get; }

    /// <summary>For each berth and step the first step from there on that is allowed when no other stay is added.</summary>
    public int[][] NextStep { get; }

    /// <summary>The first step that is allowed at any berth, or <see cref="Steps"/> when there is none.</summary>
    public int FirstStep { get; }

    public int[] WayInStart { get; }

    public int[] WayInEnd { get; }

    public int[] StayStart { get; }

    public int[] StayEnd { get; }

    public int[] WayOutStart { get; }

    public int[] WayOutEnd { get; }

    public int[] Turnaround { get; }

    public PlannedStay StayAt(int step, int berth) =>
        new(Call.Visit.CallId, Berths[berth].Code, ArrivalAt(step), Call.Visit.Stay);

    private DateTimeOffset ArrivalAt(int step) => ArrivalSteps.At(Call.Visit.RequestedArrival, step);

    private void Measure(int step, RuleBook ruleBook, CellGrid grid)
    {
        var arrival = ArrivalAt(step).UtcTicks;
        var rules = ruleBook.At(arrival);
        var movement = Movement.Of(arrival, Call.Visit.Stay, rules);
        WayInStart[step] = grid.CellBefore(movement.WayIn.Start);
        WayInEnd[step] = grid.CellAfter(movement.WayIn.End);
        StayStart[step] = grid.CellBefore(movement.Stay.Start);
        StayEnd[step] = grid.CellAfter(movement.Stay.End);
        WayOutStart[step] = grid.CellBefore(movement.WayOut.Start);
        WayOutEnd[step] = grid.CellAfter(movement.WayOut.End);
        Turnaround[step] = grid.CellsFor(rules.Turnaround.Ticks);
    }

    private int[] NextAllowed(Predicate<int> isAllowed)
    {
        var next = new int[Steps + 1];
        next[Steps] = Steps;
        for (var step = Steps - 1; step >= 0; step--)
        {
            next[step] = isAllowed(step) ? step : next[step + 1];
        }

        return next;
    }
}

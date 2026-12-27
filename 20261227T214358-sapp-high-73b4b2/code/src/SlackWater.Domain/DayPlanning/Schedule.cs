namespace SlackWater.Domain.DayPlanning;

/// <summary>The added stays of one candidate plan, and where another ship could still go among them.</summary>
internal sealed class Schedule
{
    private static readonly long StepTicks = ArrivalGrid.Step.Ticks;

    private readonly Ship[] ships;
    private readonly int berthCount;
    private readonly int[] berths;
    private readonly int[] steps;
    private readonly Placement[] placed;
    private readonly int[] positions;
    private readonly ulong[] channelBlocked = new ulong[StepSet.Words];
    private readonly ulong[] berthBlocked;
    private int count;

    public Schedule(Ship[] ships, int berthCount)
    {
        this.ships = ships;
        this.berthCount = berthCount;
        berths = new int[ships.Length];
        steps = new int[ships.Length];
        placed = new Placement[ships.Length];
        positions = new int[ships.Length];
        berthBlocked = new ulong[berthCount * StepSet.Words];
        Array.Fill(berths, -1);
        Cost = ships.Sum(ship => (long)ship.Call.Priority * DayPlanCost.LeftOutMinutes);
    }

    private readonly record struct Placement(int Ship, int Berth, long Arrival, long Departure, long Transit, long Turnaround);

    public long Cost { get; private set; }

    /// <summary>Stays looked at so far: a measure of effort that does not depend on a clock.</summary>
    public long Work { get; private set; }

    public bool IsPlaced(int ship) => berths[ship] >= 0;

    public int BerthOf(int ship) => berths[ship];

    public int StepOf(int ship) => steps[ship];

    /// <summary>Writes for every berth the first step at which the ship could be added, or -1.</summary>
    public void FindFree(int ship, int[] firstSteps)
    {
        Array.Clear(channelBlocked);
        Array.Clear(berthBlocked);
        var candidate = ships[ship];
        foreach (var span in candidate.Spans)
        {
            for (var index = 0; index < count; index++)
            {
                Block(candidate, span, in placed[index]);
            }
        }

        Work += count + berthCount + 1;
        for (var berth = 0; berth < berthCount; berth++)
        {
            firstSteps[berth] = StepSet.FirstFree(candidate.Allowed, berth * StepSet.Words, channelBlocked, berthBlocked);
        }
    }

    public void Place(int ship, int berth, int step)
    {
        var candidate = ships[ship];
        var span = candidate.Spans[0];
        for (var index = 1; step > span.Last; index++)
        {
            span = candidate.Spans[index];
        }

        var arrival = candidate.Requested + (step * StepTicks);
        berths[ship] = berth;
        steps[ship] = step;
        positions[ship] = count;
        placed[count++] = new Placement(ship, berth, arrival, arrival + candidate.Stay, span.Transit, span.Turnaround);
        Cost -= Saving(ship, step);
    }

    public void Remove(int ship)
    {
        var last = placed[--count];
        placed[positions[ship]] = last;
        positions[last.Ship] = positions[ship];
        berths[ship] = -1;
        Cost += Saving(ship, steps[ship]);
    }

    private long Saving(int ship, int step) =>
        ships[ship].Call.Priority * (DayPlanCost.LeftOutMinutes - (step * (long)ArrivalGrid.Step.TotalMinutes));

    // Each rule is turned around: which arrivals of the candidate would collide with this stay?
    private void Block(Ship candidate, RuleSpan span, in Placement other)
    {
        var turnaround = Math.Max(span.Turnaround, other.Turnaround);
        BlockArrivals(
            candidate, span, berthBlocked, other.Berth * StepSet.Words,
            other.Arrival - candidate.Stay - turnaround, other.Departure + turnaround);
        if (span.Transit > 0 && other.Transit > 0)
        {
            BlockTransit(candidate, span, other.Arrival - other.Transit, other.Arrival);
            BlockTransit(candidate, span, other.Departure, other.Departure + other.Transit);
        }
    }

    private void BlockTransit(Ship candidate, RuleSpan span, long from, long to)
    {
        // Coming in ends at the arrival; going out starts a stay later.
        BlockArrivals(candidate, span, channelBlocked, 0, from, to + span.Transit);
        BlockArrivals(candidate, span, channelBlocked, 0, from - candidate.Stay - span.Transit, to - candidate.Stay);
    }

    /// <summary>Blocks the steps whose arrival lies strictly between two moments.</summary>
    private static void BlockArrivals(Ship candidate, RuleSpan span, ulong[] sets, int offset, long after, long before)
    {
        var lower = after - candidate.Requested;
        var upper = before - candidate.Requested;
        if (upper <= span.First * StepTicks || lower >= span.Last * StepTicks)
        {
            return;
        }

        var first = lower < span.First * StepTicks ? span.First : (int)(lower / StepTicks) + 1;
        var last = upper > span.Last * StepTicks ? span.Last : (int)((upper - 1) / StepTicks);
        if (first <= last)
        {
            StepSet.AddRange(sets, offset, first, last);
        }
    }
}

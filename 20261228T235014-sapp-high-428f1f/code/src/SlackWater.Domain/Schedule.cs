namespace SlackWater.Domain;

/// <summary>Which waiting ships have a slot, and how the channel and the berths are taken by them.</summary>
internal sealed class Schedule
{
    private readonly WaitingShip[] ships;
    private readonly TakenSlot?[] slots;
    private readonly Timeline channel;
    private readonly Timeline[] berths;
    private readonly int[] berthCursors;
    private readonly int[] berthSteps;

    public Schedule(WaitingShip[] ships, int berthCount)
    {
        this.ships = ships;
        slots = new TakenSlot?[ships.Length];
        channel = new Timeline(ships.Length * 2);
        berths = [.. Enumerable.Range(0, berthCount).Select(_ => new Timeline(ships.Length))];
        berthCursors = new int[berthCount];
        berthSteps = new int[berthCount];
        Cost = ships.Sum(ship => ship.LeftOutCost);
    }

    public long Cost { get; private set; }

    /// <summary>How many transits there are. Each has a rank in order of time.</summary>
    public int TransitCount => channel.Count;

    public TakenSlot? this[int ship] => slots[ship];

    public int ShipOfTransit(int rank) => channel.OwnerAt(rank);

    public void CopyFrom(Schedule other)
    {
        Cost = other.Cost;
        Array.Copy(other.slots, slots, slots.Length);
        channel.CopyFrom(other.channel);
        for (var i = 0; i < berths.Length; i++)
        {
            berths[i].CopyFrom(other.berths[i]);
        }
    }

    public void Remove(int index)
    {
        if (slots[index] is not { } slot)
        {
            return;
        }

        channel.Remove(slot.Times.TransitIn);
        channel.Remove(slot.Times.TransitOut);
        berths[slot.Berth].Remove(slot.Times.Stay);
        slots[index] = null;
        Cost += ships[index].LeftOutCost - ships[index].CostOf(slot.Step);
    }

    /// <summary>Gives the ship the first free slot at the berths that are not to be avoided. Without one it stays left out.</summary>
    /// <returns>How many slots were looked at.</returns>
    public int PlaceAtFirstFree(int index, bool[] avoidedBerths)
    {
        var ship = ships[index];
        var looked = 0;
        foreach (var phase in ship.Phases)
        {
            var (berth, step) = FirstFree(ship, phase, avoidedBerths, ref looked);
            if (step <= phase.LastStep)
            {
                Add(index, berth, step, phase);
                break;
            }
        }

        return looked;
    }

    private void Add(int index, int berth, int step, RulePhase phase)
    {
        var ship = ships[index];
        var times = VisitTimes.At(ship.ArrivalAt(step), ship.Stay, phase.Transit);
        channel.Add(index, times.TransitIn, 0);
        channel.Add(index, times.TransitOut, 0);
        berths[berth].Add(index, times.Stay, phase.Turnaround);
        slots[index] = new TakenSlot(berth, step, times);
        Cost += ship.CostOf(step) - ship.LeftOutCost;
    }

    /// <summary>Jumps from one obstacle to the next until neither the berth nor the channel is in the way.</summary>
    private (int Berth, int Step) FirstFree(WaitingShip ship, RulePhase phase, bool[] avoidedBerths, ref int looked)
    {
        Array.Clear(berthCursors);
        Array.Clear(berthSteps);
        var inCursor = 0;
        var outCursor = 0;
        var step = Math.Max(phase.FirstStep, ship.BestStep);
        while (true)
        {
            looked++;
            var berth = FirstFreeBerth(ship, phase, step, avoidedBerths);
            if (berth < 0)
            {
                return (berth, WaitingShip.NoStep);
            }

            step = berthSteps[berth];
            var arrival = ship.ArrivalAt(step);
            var release = channel.TakenUntil(arrival - phase.Transit, arrival, 0, ref inCursor);
            if (release != Timeline.Free)
            {
                step = ship.FirstStepFrom(release + phase.Transit);
                continue;
            }

            var departure = arrival + ship.Stay;
            release = channel.TakenUntil(departure, departure + phase.Transit, 0, ref outCursor);
            if (release == Timeline.Free)
            {
                return (berth, step);
            }

            step = ship.FirstStepFrom(release - ship.Stay);
        }
    }

    /// <summary>The berth that is free first from a step on, or -1. Leaves that step in <see cref="berthSteps"/>.</summary>
    private int FirstFreeBerth(WaitingShip ship, RulePhase phase, int step, bool[] avoidedBerths)
    {
        var berth = -1;
        var first = phase.LastStep + 1;
        for (var i = 0; i < berths.Length; i++)
        {
            if (avoidedBerths[i])
            {
                continue;
            }

            if (berthSteps[i] <= step)
            {
                berthSteps[i] = FirstFreeAtBerth(ship, phase, i, step);
            }

            if (berthSteps[i] < first)
            {
                first = berthSteps[i];
                berth = i;
            }
        }

        return berth;
    }

    private int FirstFreeAtBerth(WaitingShip ship, RulePhase phase, int berth, int step)
    {
        step = ship.NextSlot(berth, step);
        while (step <= phase.LastStep)
        {
            var arrival = ship.ArrivalAt(step);
            var release = berths[berth].TakenUntil(arrival, arrival + ship.Stay, phase.Turnaround, ref berthCursors[berth]);
            if (release == Timeline.Free)
            {
                return step;
            }

            step = ship.NextSlot(berth, ship.FirstStepFrom(release));
        }

        return WaitingShip.NoStep;
    }
}

/// <summary>The slot of a ship: a berth, given by its place in the order of preference, and an arrival step.</summary>
internal sealed record TakenSlot(int Berth, int Step, VisitTimes Times);

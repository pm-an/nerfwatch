namespace SlackWater.Domain;

/// <summary>A call to place, with every slot the harbour allows it as long as no other waiting call is placed.</summary>
internal sealed class WaitingShip
{
    public const int NoStep = int.MaxValue;

    private readonly DayCall call;
    private readonly int[][] nextSlots;

    public WaitingShip(Harbour harbour, DayCall call)
    {
        this.call = call;
        FirstArrival = ArrivalSteps.ArrivalAt(call.Visit, 0);
        Stay = call.Visit.Stay.Ticks;
        Phases = [.. PhasesOf(harbour, call.Visit)];
        nextSlots = [.. harbour.BerthsByPreference.Select(berth => NextSlots(harbour, berth))];
        BestStep = nextSlots.Select(next => next[0]).DefaultIfEmpty(NoStep).Min();
    }

    public Visit Visit => call.Visit;

    public int Priority => call.Priority;

    public long FirstArrival { get; }

    public long Stay { get; }

    public RulePhase[] Phases { get; }

    /// <summary>The first step any berth allows, or <see cref="NoStep"/>.</summary>
    public int BestStep { get; }

    public bool CanBePlaced => BestStep != NoStep;

    public long LeftOutCost => PlanCost.OfLeavingOut(call);

    public long LowestCost => CanBePlaced ? CostOf(BestStep) : LeftOutCost;

    public long CostOf(int step) => PlanCost.OfWaiting(call, step * ArrivalSteps.Minutes);

    public long ArrivalAt(int step) => FirstArrival + (step * ArrivalSteps.Ticks);

    /// <summary>The first step the berth allows from this one on, or <see cref="NoStep"/>.</summary>
    public int NextSlot(int berth, int step) => step < ArrivalSteps.Count ? nextSlots[berth][step] : NoStep;

    public int FirstStepFrom(long moment) =>
        (int)Math.Min((moment - FirstArrival + ArrivalSteps.Ticks - 1) / ArrivalSteps.Ticks, ArrivalSteps.Count);

    private static IEnumerable<RulePhase> PhasesOf(Harbour harbour, Visit visit)
    {
        var first = 0;
        for (var step = 1; step <= ArrivalSteps.Count; step++)
        {
            var rules = harbour.RulesAt(ArrivalSteps.ArrivalAt(visit, first));
            if (step == ArrivalSteps.Count || harbour.RulesAt(ArrivalSteps.ArrivalAt(visit, step)) != rules)
            {
                yield return new RulePhase(first, step - 1, rules.Transit.Ticks, rules.Turnaround.Ticks);
                first = step;
            }
        }
    }

    private int[] NextSlots(Harbour harbour, Berth berth)
    {
        var slots = new int[ArrivalSteps.Count];
        var next = NoStep;
        for (var step = ArrivalSteps.Count - 1; step >= 0; step--)
        {
            next = harbour.Allows(Visit, berth, ArrivalAt(step)) ? step : next;
            slots[step] = next;
        }

        return slots;
    }
}

/// <summary>The arrival steps, both ends included, that fall under one version of the rules.</summary>
internal sealed record RulePhase(int FirstStep, int LastStep, long Transit, long Turnaround);

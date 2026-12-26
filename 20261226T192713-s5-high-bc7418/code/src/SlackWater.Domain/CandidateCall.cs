namespace SlackWater.Domain;

/// <summary>A waiting call with every slot it could take if no other waiting call were placed.</summary>
internal sealed class CandidateCall
{
    private const int BitsPerWord = 64;

    public CandidateCall(DayCall call, IReadOnlyList<RulesPeriod> rulesPeriods, bool[][] freeByBerthAndStep)
    {
        Visit = call.Visit;
        Priority = call.Priority;
        RulesPeriods = rulesPeriods;
        var stepCount = freeByBerthAndStep[0].Length;
        Steps = [.. Enumerable.Range(0, stepCount).Where(step => Array.Exists(freeByBerthAndStep, free => free[step]))];
        SlotsBefore = [.. Enumerable.Range(0, stepCount + 1).Select(CountSlotsBefore)];
        WordCount = (Steps.Length + BitsPerWord - 1) / BitsPerWord;
        FreeWords = new ulong[freeByBerthAndStep.Length * WordCount];
        for (var berth = 0; berth < freeByBerthAndStep.Length; berth++)
        {
            for (var slot = 0; slot < Steps.Length; slot++)
            {
                if (freeByBerthAndStep[berth][Steps[slot]])
                {
                    FreeWords[(berth * WordCount) + (slot / BitsPerWord)] |= 1UL << slot;
                }
            }
        }
    }

    public Visit Visit { get; }

    public int Priority { get; }

    public IReadOnlyList<RulesPeriod> RulesPeriods { get; }

    /// <summary>The delay of each slot, in steps after the requested arrival, ascending.</summary>
    public int[] Steps { get; }

    /// <summary>For each step, the number of slots with a shorter delay.</summary>
    public int[] SlotsBefore { get; }

    public int WordCount { get; }

    /// <summary>One bit per slot, <see cref="WordCount"/> words per berth.</summary>
    public ulong[] FreeWords { get; }

    public bool IsFree(int slot, int berth) =>
        ((FreeWords[(berth * WordCount) + (slot / BitsPerWord)] >> slot) & 1) != 0;

    public DateTimeOffset Arrival(int slot) => Visit.RequestedArrival + (Steps[slot] * CandidateFinder.Step);

    private int CountSlotsBefore(int step)
    {
        var index = Array.BinarySearch(Steps, step);
        return index < 0 ? ~index : index;
    }
}

/// <summary>The steps, from first up to but excluding end, at which an arrival falls under one version of the rules.</summary>
internal sealed record RulesPeriod(int FirstStep, int EndStep, HarbourRules Rules);

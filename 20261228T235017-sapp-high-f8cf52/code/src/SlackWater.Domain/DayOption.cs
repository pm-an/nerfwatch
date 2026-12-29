namespace SlackWater.Domain;

/// <summary>
/// Where one call could go if no other call were added. Times are whole minutes from an origin;
/// an arrival between two minutes is widened by one, so that rounding never brings ships closer.
/// </summary>
internal sealed class DayOption
{
    private const long Minute = TimeSpan.TicksPerMinute;

    private DayOption(DayCall call, int berthCount)
    {
        Call = call;
        Steps = new StepSet?[berthCount];
        Stay = Minutes(call.Visit.Stay.Ticks);
    }

    public DayCall Call { get; }

    /// <summary>Per berth the steps that break no rule, or null when there are none.</summary>
    public StepSet?[] Steps { get; }

    public int[] Transit { get; } = new int[ArrivalSteps.Count];

    public int[] Turnaround { get; } = new int[ArrivalSteps.Count];

    public int Stay { get; }

    /// <summary>How many berth and step combinations there are to choose from.</summary>
    public int Choices { get; private set; }

    public int EarliestStep { get; private set; } = ArrivalSteps.Count;

    /// <summary>The minute of step 0, set by <see cref="Anchor"/>.</summary>
    public int Start { get; private set; }

    public int Blur { get; private set; }

    public static DayOption? For(Harbour harbour, IReadOnlyList<Berth> berths, DayCall call)
    {
        var option = new DayOption(call, berths.Count);
        for (var step = 0; step <= ArrivalSteps.Last; step++)
        {
            var approach = harbour.Approach(call.Visit, ArrivalSteps.ArrivalAt(call.Visit, step));
            if (approach.Passable)
            {
                option.Consider(harbour, berths, step, approach);
            }
        }

        return option.EarliestStep <= ArrivalSteps.Last ? option : null;
    }

    public void Anchor(long origin)
    {
        var offset = Call.Visit.RequestedArrival.UtcTicks - origin;
        Start = (int)(offset / Minute);
        Blur = offset % Minute == 0 ? 0 : 1;
    }

    private void Consider(Harbour harbour, IReadOnlyList<Berth> berths, int step, Approach approach)
    {
        Transit[step] = Minutes(approach.Rules.Transit.Ticks);
        Turnaround[step] = Minutes(approach.Rules.Turnaround.Ticks);
        for (var berth = 0; berth < berths.Count; berth++)
        {
            if (harbour.BrokenRules(Call.Visit, berths[berth], approach).Count == 0)
            {
                (Steps[berth] ??= new StepSet()).Add(step);
                EarliestStep = Math.Min(EarliestStep, step);
                Choices++;
            }
        }
    }

    private static int Minutes(long ticks) => (int)((ticks + Minute - 1) / Minute);
}

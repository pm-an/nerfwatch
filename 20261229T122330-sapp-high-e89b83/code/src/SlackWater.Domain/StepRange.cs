namespace SlackWater.Domain;

/// <summary>
/// A range of steps between two arrivals, both ends included. Plain fields, because the search reads them in its
/// innermost loop and an unoptimised build does not inline properties.
/// </summary>
internal readonly struct StepRange(int first, int last)
{
    public readonly int First = first;
    public readonly int Last = last;

    /// <summary>False when no two arrivals within reach of their calls lie this far apart.</summary>
    public bool CanMatch => First <= Last && First < ArrivalSteps.Count && Last > -ArrivalSteps.Count;

    /// <summary>
    /// The steps between my arrival and theirs at which two periods overlap. Each period is relative to the arrival of
    /// its own ship; the lead is my requested arrival minus theirs.
    /// </summary>
    public static StepRange Overlapping(Period mine, Period theirs, long lead)
    {
        if (mine.From >= mine.To || theirs.From >= theirs.To)
        {
            return new StepRange(0, -1);
        }

        var first = Math.Floor((decimal)(theirs.From - mine.To - lead) / ArrivalSteps.TicksPerStep) + 1;
        var last = Math.Ceiling((decimal)(theirs.To - mine.From - lead) / ArrivalSteps.TicksPerStep) - 1;
        return new StepRange(Clamp(first), Clamp(last));
    }

    public bool Contains(int steps) => First <= steps && steps <= Last;

    private static int Clamp(decimal steps) => (int)Math.Clamp(steps, -ArrivalSteps.Count, ArrivalSteps.Count);
}

namespace SlackWater.Domain.DayPlanning;

/// <summary>The steps, counted from the step of a ship at a berth, at which another cannot have that berth.</summary>
internal readonly struct BerthConflict
{
    public readonly int First;
    public readonly int Last;

    public BerthConflict(DayOption arriving, DayOption present)
    {
        var turnaround = Math.Max(arriving.Rules.Turnaround.Ticks, present.Rules.Turnaround.Ticks);
        var ahead = arriving.ArrivalAt(0) - present.ArrivalAt(0);
        First = StepMath.FirstAfter(-arriving.Stay - turnaround - ahead);
        Last = StepMath.LastBefore(present.Stay + turnaround - ahead);
    }
}

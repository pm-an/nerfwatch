namespace SlackWater.Domain;

/// <summary>
/// One call under one version of the rules, for the arrivals at which that version is in force.
/// All ranges hold for an arrival at step 0 and move along with the arrival.
/// </summary>
internal sealed record CallVariant(int Id, int Call, StepRange Arrivals, TransitEnd EntryEnd, TransitEnd ExitEnd)
{
    /// <summary>For each transit grid the ends that this ship's entry and exit rule out for another transit.</summary>
    public required (StepRange Entry, StepRange Exit)[] BlockedEnds { get; init; }

    /// <summary>For each other variant the arrivals at the same berth that this ship's stay rules out.</summary>
    public required StepRange[] BlockedArrivals { get; init; }
}

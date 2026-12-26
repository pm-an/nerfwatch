namespace SlackWater.Domain;

/// <summary>A slot that is valid beside the fixed stays. Moments are UTC ticks because the search compares them millions of times.</summary>
internal sealed class SlotOption(Slot slot, TimeSpan stay, HarbourRules rules, double cost)
{
    private readonly string berthCode = slot.BerthCode;
    private readonly long enters = (slot.Arrival - rules.Transit).UtcTicks;
    private readonly long arrives = slot.Arrival.UtcTicks;
    private readonly long departs = (slot.Arrival + stay).UtcTicks;
    private readonly long clears = (slot.Arrival + stay + rules.Transit).UtcTicks;
    private readonly long turnaround = rules.Turnaround.Ticks;

    public Slot Slot { get; } = slot;

    public double Cost { get; } = cost;

    /// <summary>How far the claim on channel and berth extends beyond the stay.</summary>
    public TimeSpan Reach { get; } = rules.Transit + rules.Turnaround;

    /// <summary>False when no option of one call from the earliest to the latest can conflict, given the longest reach of all.</summary>
    public bool IsNear(SlotOption earliest, SlotOption latest, TimeSpan longestReach)
    {
        var margin = 2 * longestReach.Ticks;
        return earliest.arrives < departs + margin && arrives < latest.departs + margin;
    }

    public bool ConflictsWith(SlotOption other)
    {
        // Each stay must keep the turnaround of its own rules version, so the longer one decides.
        var gap = turnaround > other.turnaround ? turnaround : other.turnaround;
        if (enters >= other.clears + gap || other.enters >= clears + gap)
        {
            return false;
        }

        return (enters < other.arrives && other.enters < arrives)
            || (enters < other.clears && other.departs < arrives)
            || (departs < other.arrives && other.enters < clears)
            || (departs < other.clears && other.departs < clears)
            || (arrives < other.departs + gap && other.arrives < departs + gap && berthCode == other.berthCode);
    }
}

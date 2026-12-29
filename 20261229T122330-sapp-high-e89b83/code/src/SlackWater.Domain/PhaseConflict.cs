namespace SlackWater.Domain;

/// <summary>The steps between two placed calls that break a rule: in the channel always, at a berth when they share it.</summary>
internal sealed record PhaseConflict(StepRange[] Channel, StepRange Berth)
{
    /// <summary>False when the two calls can never meet, wherever they are placed.</summary>
    public bool CanMatch => Channel.Length > 0 || Berth.CanMatch;

    public bool Forbids(int difference, bool shareBerth) =>
        (shareBerth && Berth.Contains(difference)) || Array.Exists(Channel, range => range.Contains(difference));
}

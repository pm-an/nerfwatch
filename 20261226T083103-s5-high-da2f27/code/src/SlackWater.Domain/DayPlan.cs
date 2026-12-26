namespace SlackWater.Domain;

/// <summary>A placement for every call, in the order of the calls, and what they cost together.</summary>
internal sealed record DayPlan(DayPlacement[] Placements, int Cost);

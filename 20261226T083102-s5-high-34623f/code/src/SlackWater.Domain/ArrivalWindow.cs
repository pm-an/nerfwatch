namespace SlackWater.Domain;

/// <summary>
/// Consecutive arrival steps, in ticks, for which the fixed state leaves the same berths open under one version of the rules.
/// Berths are indexes, the preferred one first.
/// </summary>
internal sealed record ArrivalWindow(long First, long Last, long Transit, long Turnaround, int[] Berths);

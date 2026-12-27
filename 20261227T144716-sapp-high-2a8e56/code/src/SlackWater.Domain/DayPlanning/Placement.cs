namespace SlackWater.Domain.DayPlanning;

/// <summary>A candidate at a berth and an arrival step, all by index.</summary>
internal readonly record struct Placement(int Candidate, int Berth, int Step);

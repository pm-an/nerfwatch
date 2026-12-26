namespace SlackWater.Domain;

/// <summary>A berth, by its position in the day problem, and the steps of delay before arrival.</summary>
internal readonly record struct Placement(int Berth, int Step);

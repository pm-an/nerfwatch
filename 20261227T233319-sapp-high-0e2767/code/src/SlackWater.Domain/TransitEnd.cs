namespace SlackWater.Domain;

/// <summary>
/// The end of a transit as a step on a grid. Transits share a grid when they last equally long
/// and end a whole number of steps apart, which is nearly always the case.
/// </summary>
internal readonly record struct TransitEnd(int Grid, int Step);

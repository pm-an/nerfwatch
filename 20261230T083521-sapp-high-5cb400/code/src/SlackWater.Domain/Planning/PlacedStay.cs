namespace SlackWater.Domain.Planning;

/// <summary>A planned stay with the transit time of the rules valid at its arrival. All values are ticks.</summary>
internal readonly record struct PlacedStay(Guid CallId, string BerthCode, long Arrival, long Departure, long Transit);

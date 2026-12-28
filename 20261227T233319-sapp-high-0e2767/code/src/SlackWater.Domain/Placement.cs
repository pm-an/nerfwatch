namespace SlackWater.Domain;

/// <summary>Where a call is in a day plan. A call without a variant is left out.</summary>
internal readonly record struct Placement(CallVariant? Variant, int Berth, int Step);

namespace SlackWater.Domain;

/// <summary>A call with every arrival the fixed state allows it, earliest first.</summary>
internal sealed record PlaceableCall(Visit Visit, int Priority, ArrivalWindow[] Windows);

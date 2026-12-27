namespace SlackWater.Domain;

/// <summary>
/// One visit at one arrival, as far as it is the same for every berth. The lowest tides are null
/// when the tide is not known for the whole visit.
/// </summary>
internal readonly record struct Passage(
    HarbourRules Rules,
    Period Inbound,
    Period Moored,
    Period Outbound,
    decimal? LowestInChannel,
    decimal? LowestAtBerth);

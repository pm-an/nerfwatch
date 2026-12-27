namespace SlackWater.Domain;

/// <summary>How long after the requested arrival a ship may still be offered a place.</summary>
public static class PlanningHorizon
{
    public const int Hours = 48;

    public static TimeSpan Length { get; } = TimeSpan.FromHours(Hours);
}

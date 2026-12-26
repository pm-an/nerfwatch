namespace SlackWater.Domain;

/// <summary>A copy of a schedule: the berthings of the placed ships, in order of ship.</summary>
internal sealed class Plan(HarbourSchedule schedule)
{
    public long Cost { get; } = schedule.Cost;

    public IReadOnlyList<Berthing> Berthings { get; } = [.. schedule.Placed.OfType<Berthing>()];
}

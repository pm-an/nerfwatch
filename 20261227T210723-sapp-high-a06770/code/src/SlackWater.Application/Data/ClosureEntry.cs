namespace SlackWater.Application.Data;

public sealed class ClosureEntry
{
    public long Id { get; private set; }

    public Guid PublicId { get; init; }

    public DateTimeOffset From { get; init; }

    public DateTimeOffset To { get; init; }

    public required string Reason { get; init; }
}

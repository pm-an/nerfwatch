namespace SlackWater.Application.Entities;

public sealed class HarbourClosure
{
    public int Id { get; private set; }

    public Guid PublicId { get; private set; } = Guid.NewGuid();

    public required DateTimeOffset From { get; init; }

    public required DateTimeOffset To { get; init; }

    public required string Reason { get; init; }
}

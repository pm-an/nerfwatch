namespace SlackWater.Application.Data;

public sealed class HarbourClosure
{
    public int Id { get; private set; }

    public required Guid PublicId { get; init; }

    public required DateTimeOffset From { get; init; }

    public required DateTimeOffset To { get; init; }

    public required string Reason { get; init; }
}

namespace SlackWater.Domain;

/// <summary>A closure as the harbour keeps it, with an identity of its own.</summary>
public sealed class HarbourClosure
{
    public long Id { get; private set; }

    public Guid PublicId { get; private set; } = Guid.CreateVersion7();

    public required DateTimeOffset From { get; init; }

    public required DateTimeOffset To { get; init; }

    public required string Reason { get; init; }

    public Closure ToClosure() => new(From, To, Reason);
}

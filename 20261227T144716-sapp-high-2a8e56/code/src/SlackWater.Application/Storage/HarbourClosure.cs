using SlackWater.Domain;

namespace SlackWater.Application.Storage;

/// <summary>A stored closure with its public id.</summary>
public sealed class HarbourClosure
{
    public long Id { get; private set; }

    public required Guid PublicId { get; init; }

    public required DateTimeOffset From { get; init; }

    public required DateTimeOffset To { get; init; }

    public required string Reason { get; init; }

    public Closure ToClosure() => new(From, To, Reason);
}

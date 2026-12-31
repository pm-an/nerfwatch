using SlackWater.Domain;

namespace SlackWater.Application.Common;

public sealed class AnnouncedClosure
{
    public long Id { get; init; }

    public required Guid PublicId { get; init; }

    public required DateTimeOffset From { get; init; }

    public required DateTimeOffset To { get; init; }

    public required string Reason { get; init; }

    public Closure ToClosure() => new(From, To, Reason);
}

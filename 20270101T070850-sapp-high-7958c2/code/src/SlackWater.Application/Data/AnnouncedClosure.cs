using SlackWater.Domain;

namespace SlackWater.Application.Data;

/// <summary>A closure as it is stored, with the id by which the outside world knows it.</summary>
public sealed record AnnouncedClosure(Guid PublicId, DateTimeOffset From, DateTimeOffset To, string Reason)
{
    public Closure ToClosure() => new(From, To, Reason);
}

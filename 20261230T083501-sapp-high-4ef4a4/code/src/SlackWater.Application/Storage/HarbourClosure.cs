using SlackWater.Domain;

namespace SlackWater.Application.Storage;

/// <summary>A closure with the id under which the API knows it.</summary>
public sealed record HarbourClosure(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason)
{
    public Closure ToClosure() => new(From, To, Reason);
}

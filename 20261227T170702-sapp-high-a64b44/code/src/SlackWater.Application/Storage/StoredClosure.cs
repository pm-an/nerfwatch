using SlackWater.Domain;

namespace SlackWater.Application.Storage;

public sealed class StoredClosure(Guid publicId, DateTimeOffset from, DateTimeOffset to, string reason)
{
    public Guid PublicId { get; private set; } = publicId;

    public DateTimeOffset From { get; private set; } = from;

    public DateTimeOffset To { get; private set; } = to;

    public string Reason { get; private set; } = reason;

    public Closure ToClosure() => new(From, To, Reason);
}

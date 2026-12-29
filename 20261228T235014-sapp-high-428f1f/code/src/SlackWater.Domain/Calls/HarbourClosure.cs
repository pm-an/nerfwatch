namespace SlackWater.Domain.Calls;

/// <summary>A closure as the harbour keeps it, with an id to refer to.</summary>
public sealed class HarbourClosure(Guid publicId, DateTimeOffset from, DateTimeOffset to, string reason)
{
    public long Id { get; private set; }

    public Guid PublicId { get; private set; } = publicId;

    public DateTimeOffset From { get; private set; } = from;

    public DateTimeOffset To { get; private set; } = to;

    public string Reason { get; private set; } = reason;
}

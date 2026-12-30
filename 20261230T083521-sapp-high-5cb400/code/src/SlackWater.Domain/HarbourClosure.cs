namespace SlackWater.Domain;

/// <summary>A closure as the harbour keeps it, with an id that may leave the system.</summary>
public sealed class HarbourClosure
{
    private HarbourClosure()
    {
    }

    public HarbourClosure(DateTimeOffset from, DateTimeOffset to, string reason)
    {
        PublicId = Guid.NewGuid();
        From = from.ToUniversalTime();
        To = to.ToUniversalTime();
        Reason = reason;
    }

    public int Id { get; private set; }

    public Guid PublicId { get; private set; }

    public DateTimeOffset From { get; private set; }

    public DateTimeOffset To { get; private set; }

    public string Reason { get; private set; } = string.Empty;

    public Closure ToClosure() => new(From, To, Reason);
}

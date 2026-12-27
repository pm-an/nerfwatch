namespace SlackWater.Domain;

/// <summary>A closure as the harbour keeps it, with the id it is known by.</summary>
public sealed class HarbourClosure
{
    private HarbourClosure()
    {
    }

    public HarbourClosure(Guid publicId, Closure closure)
    {
        PublicId = publicId;
        From = closure.From;
        To = closure.To;
        Reason = closure.Reason;
    }

    public int Id { get; private set; }

    public Guid PublicId { get; private set; }

    public DateTimeOffset From { get; private set; }

    public DateTimeOffset To { get; private set; }

    public string Reason { get; private set; } = string.Empty;

    public Closure ToClosure() => new(From, To, Reason);
}

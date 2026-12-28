namespace SlackWater.Domain;

/// <summary>A closure as it is stored, with its identity.</summary>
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

    public long Id { get; private set; }

    public Guid PublicId { get; private set; }

    public DateTimeOffset From { get; private set; }

    public DateTimeOffset To { get; private set; }

    public string Reason { get; private set; } = null!;
}

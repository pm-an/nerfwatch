namespace SlackWater.Domain;

/// <summary>A closure as the harbour keeps it, with an identity of its own.</summary>
public sealed class RecordedClosure
{
    private RecordedClosure()
    {
    }

    public RecordedClosure(Closure closure)
    {
        PublicId = Guid.NewGuid();
        From = closure.From;
        To = closure.To;
        Reason = closure.Reason;
    }

    public long Id { get; private set; }

    public Guid PublicId { get; private set; }

    public DateTimeOffset From { get; private set; }

    public DateTimeOffset To { get; private set; }

    public string Reason { get; private set; } = string.Empty;
}

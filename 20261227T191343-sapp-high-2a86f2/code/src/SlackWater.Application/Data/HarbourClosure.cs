using SlackWater.Domain;

namespace SlackWater.Application.Data;

/// <summary>A stored closure.</summary>
public sealed class HarbourClosure
{
    private HarbourClosure(string reason) => Reason = reason;

    public long Id { get; private set; }

    public Guid PublicId { get; private set; }

    public DateTimeOffset From { get; private set; }

    public DateTimeOffset To { get; private set; }

    public string Reason { get; private set; }

    public static HarbourClosure Of(Closure closure) =>
        new(closure.Reason) { PublicId = Guid.NewGuid(), From = closure.From, To = closure.To };
}

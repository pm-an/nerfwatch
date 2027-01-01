using SlackWater.Application.Data;

namespace SlackWater.Application.Closures;

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason)
{
    public static ClosureResponse For(AnnouncedClosure closure) => new(closure.PublicId, closure.From, closure.To, closure.Reason);
}

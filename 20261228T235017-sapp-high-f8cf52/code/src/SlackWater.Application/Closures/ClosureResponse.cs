using System.Linq.Expressions;
using SlackWater.Application.Data;

namespace SlackWater.Application.Closures;

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason)
{
    public static readonly Expression<Func<HarbourClosure, ClosureResponse>> Projection =
        closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason);

    private static readonly Func<HarbourClosure, ClosureResponse> Map = Projection.Compile();

    public static ClosureResponse Of(HarbourClosure closure) => Map(closure);
}

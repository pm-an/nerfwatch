using System.Linq.Expressions;
using SlackWater.Application.Data;

namespace SlackWater.Application.Closures;

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason)
{
    public static Expression<Func<ClosureEntry, ClosureResponse>> Projection { get; } =
        closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason);

    private static readonly Func<ClosureEntry, ClosureResponse> Project = Projection.Compile();

    public static ClosureResponse Of(ClosureEntry closure) => Project(closure);
}

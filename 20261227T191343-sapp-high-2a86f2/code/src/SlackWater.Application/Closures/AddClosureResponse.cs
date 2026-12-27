using System.Linq.Expressions;
using SlackWater.Application.Calls;
using SlackWater.Application.Data;

namespace SlackWater.Application.Closures;

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason)
{
    internal static readonly Expression<Func<HarbourClosure, ClosureResponse>> Projection =
        closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason);

    private static readonly Func<HarbourClosure, ClosureResponse> Project = Projection.Compile();

    internal static ClosureResponse Of(HarbourClosure closure) => Project(closure);
}

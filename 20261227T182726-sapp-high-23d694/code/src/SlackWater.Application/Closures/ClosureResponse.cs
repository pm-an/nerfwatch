using System.Linq.Expressions;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason)
{
    internal static readonly Expression<Func<HarbourClosure, ClosureResponse>> Projection =
        closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason);

    internal static readonly Func<HarbourClosure, ClosureResponse> Of = Projection.Compile();
}

using SlackWater.Application.Calls;

namespace SlackWater.Application.Closures;

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

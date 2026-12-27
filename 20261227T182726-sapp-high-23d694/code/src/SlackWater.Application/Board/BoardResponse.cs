using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Domain;

namespace SlackWater.Application.Board;

public sealed record BoardResponse(
    IReadOnlyList<Berth> Berths,
    IReadOnlyList<CallResponse> Calls,
    IReadOnlyList<ClosureResponse> Closures,
    IReadOnlyList<TidePoint> Tides,
    IReadOnlyList<RulesResponse> Rules);

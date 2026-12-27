using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Board;

internal sealed class GetBoardHandler(IHarbourDb db) : IHandler<GetBoardQuery, BoardResponse>
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery request, CancellationToken cancellationToken)
    {
        var (from, to) = (request.From.GetValueOrDefault(), request.To.GetValueOrDefault());
        return new BoardResponse(
            await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await CallsIn(from, to).ToListAsync(cancellationToken),
            await db.Closures
                .Where(closure => closure.From < to && closure.To > from)
                .OrderBy(closure => closure.From)
                .Select(ClosureResponse.Projection)
                .ToListAsync(cancellationToken),
            await TidesAround(from, to).ToListAsync(cancellationToken),
            await db.Rules
                .OrderBy(rules => rules.ValidFrom)
                .Select(rules => new RulesResponse(
                    rules.ValidFrom,
                    rules.ChannelDepth,
                    rules.UnderKeelClearance,
                    rules.BerthClearance,
                    (int)rules.Turnaround.TotalMinutes,
                    (int)rules.Transit.TotalMinutes))
                .ToListAsync(cancellationToken));
    }

    private IQueryable<CallResponse> CallsIn(DateTimeOffset from, DateTimeOffset to) => db.Calls
        .ToPlan()
        .Union(db.PlannedIn(from, to))
        .OrderBy(call => call.RequestedArrival)
        .ThenBy(call => call.Id)
        .Select(CallResponse.Projection);

    /// <summary>The points in the period and the nearest one on each side, so that the curve reaches both edges.</summary>
    private IQueryable<TidePoint> TidesAround(DateTimeOffset from, DateTimeOffset to)
    {
        var before = db.Tides.Where(point => point.At < from);
        var after = db.Tides.Where(point => point.At >= to);
        return db.Tides.AsNoTracking()
            .Where(point => point.At >= (before.Max(earlier => (DateTimeOffset?)earlier.At) ?? from))
            .Where(point => point.At <= (after.Min(later => (DateTimeOffset?)later.At) ?? to))
            .OrderBy(point => point.At);
    }
}

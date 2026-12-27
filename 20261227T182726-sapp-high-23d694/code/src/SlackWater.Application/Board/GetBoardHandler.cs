using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Harbours;
using SlackWater.Domain;

namespace SlackWater.Application.Board;

internal sealed class GetBoardHandler(IHarbourDb db) : IHandler<GetBoardQuery, BoardResponse>
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery request, CancellationToken cancellationToken)
    {
        var (from, to) = request;
        return new BoardResponse(
            await db.Berths.OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await CallsInView(from, to)
                .OrderBy(call => call.RequestedArrival).ThenBy(call => call.Id)
                .Select(CallResponse.Projection)
                .ToListAsync(cancellationToken),
            await db.Closures.AsNoTracking().Overlapping(from, to)
                .OrderBy(closure => closure.From).ThenBy(closure => closure.Id)
                .Select(ClosureResponse.Projection)
                .ToListAsync(cancellationToken),
            await db.Tides.Around(from, to).ToListAsync(cancellationToken),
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

    /// <summary>
    /// The calls without a valid plan, whatever their time, and the planned ones that move or lie in the harbour in the
    /// period. A transit takes as long as the rules at the arrival say.
    /// </summary>
    private IQueryable<ShipCall> CallsInView(DateTimeOffset from, DateTimeOffset to) =>
        db.Calls.AsNoTracking()
            .Select(call => new
            {
                Call = call,
                Transit = db.Rules
                    .Where(rules => rules.ValidFrom <= call.PlannedArrival)
                    .OrderByDescending(rules => rules.ValidFrom)
                    .Select(rules => (TimeSpan?)rules.Transit)
                    .FirstOrDefault() ?? db.Rules.OrderBy(rules => rules.ValidFrom).Select(rules => rules.Transit).First(),
            })
            .Where(entry => entry.Call.Status == CallStatus.Waiting
                || entry.Call.Status == CallStatus.NeedsReplan
                || (entry.Call.Status == CallStatus.Planned
                    && entry.Call.PlannedArrival - entry.Transit < to
                    && entry.Call.PlannedArrival!.Value.AddMinutes(entry.Call.StayMinutes) + entry.Transit > from))
            .Select(entry => entry.Call);
}

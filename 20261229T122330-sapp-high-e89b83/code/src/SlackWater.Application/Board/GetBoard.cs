using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Board;

public sealed record GetBoardQuery(DateTimeOffset? From, DateTimeOffset? To);

public sealed record BoardResponse(
    IReadOnlyList<Berth> Berths,
    IReadOnlyList<CallResponse> Calls,
    IReadOnlyList<ClosureResponse> Closures,
    IReadOnlyList<TidePoint> Tides,
    IReadOnlyList<RulesResponse> Rules);

public sealed record RulesResponse(
    DateTimeOffset ValidFrom,
    decimal ChannelDepth,
    decimal UnderKeelClearance,
    decimal BerthClearance,
    int TurnaroundMinutes,
    int TransitMinutes);

internal sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    private static readonly TimeSpan _longestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator()
    {
        RuleFor(board => board.From).NotNull();
        RuleFor(board => board.To).NotNull();
        When(board => board.From.HasValue && board.To.HasValue, () => RuleFor(board => board.To)
            .GreaterThan(board => board.From).WithMessage(InputErrors.EndBeforeStart)
            .Must((board, to) => to - board.From <= _longestPeriod).WithMessage(InputErrors.PeriodTooLong));
    }
}

internal sealed class GetBoardHandler(IHarbourDb db) : IHandler<GetBoardQuery, BoardResponse>
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery request, CancellationToken cancellationToken)
    {
        var (from, to) = (request.From!.Value, request.To!.Value);
        return new BoardResponse(
            await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await CallsInView(from, to).ToListAsync(cancellationToken),
            await db.Closures
                .Where(closure => closure.From < to && closure.To > from)
                .OrderBy(closure => closure.From)
                .Select(closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason))
                .ToListAsync(cancellationToken),
            await TidesInView(from, to).ToListAsync(cancellationToken),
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

    /// <summary>Every call that still needs a place, and every planned one whose visit, transits included, is in view.</summary>
    private IQueryable<CallResponse> CallsInView(DateTimeOffset from, DateTimeOffset to) =>
        db.Calls
            .Select(call => new
            {
                Call = call,
                Transit = db.Rules
                    .Where(rules => rules.ValidFrom <= call.PlannedArrival)
                    .OrderByDescending(rules => rules.ValidFrom)
                    .Select(rules => rules.Transit)
                    .FirstOrDefault(),
            })
            .Where(visit => visit.Call.Status == CallStatus.Waiting
                || visit.Call.Status == CallStatus.NeedsReplan
                || (visit.Call.Status == CallStatus.Planned
                    && visit.Call.PlannedArrival - visit.Transit < to
                    && visit.Call.PlannedArrival + visit.Call.Stay + visit.Transit > from))
            .Select(visit => visit.Call)
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .Select(CallResponse.Projection);

    /// <summary>The points in the period and the nearest one on each side, so that the curve reaches both edges.</summary>
    private IQueryable<TidePoint> TidesInView(DateTimeOffset from, DateTimeOffset to) =>
        db.TidePoints.AsNoTracking()
            .Where(point => !db.TidePoints.Any(later => later.At > point.At && later.At < from)
                && !db.TidePoints.Any(earlier => earlier.At < point.At && earlier.At >= to))
            .OrderBy(point => point.At);
}

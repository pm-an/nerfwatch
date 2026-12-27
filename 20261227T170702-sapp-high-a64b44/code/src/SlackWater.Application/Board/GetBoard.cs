using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Board;

public sealed record GetBoardQuery(DateTimeOffset? From, DateTimeOffset? To);

public sealed record RulesResponse(
    DateTimeOffset ValidFrom,
    decimal ChannelDepth,
    decimal UnderKeelClearance,
    decimal BerthClearance,
    int TurnaroundMinutes,
    int TransitMinutes);

public sealed record BoardResponse(
    IReadOnlyList<Berth> Berths,
    IReadOnlyList<CallResponse> Calls,
    IReadOnlyList<ClosureResponse> Closures,
    IReadOnlyList<TidePoint> Tides,
    IReadOnlyList<RulesResponse> Rules);

internal sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    private const int LongestPeriodDays = 31;

    public GetBoardValidator()
    {
        RuleFor(query => query.From).NotNull().WithMessage(ErrorTexts.Required);
        RuleFor(query => query.To).NotNull().WithMessage(ErrorTexts.Required);
        When(query => query.From is not null && query.To is not null, () => RuleFor(query => query.To - query.From)
            .GreaterThan(TimeSpan.Zero).WithMessage(ErrorTexts.EndBeforeStart)
            .LessThanOrEqualTo(TimeSpan.FromDays(LongestPeriodDays)).WithMessage(ErrorTexts.PeriodTooLong(LongestPeriodDays))
            .OverridePropertyName(nameof(GetBoardQuery.To)));
    }
}

internal sealed class GetBoardHandler(IHarbourDb db) : IHandler<GetBoardQuery, BoardResponse>
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery request, CancellationToken cancellationToken)
    {
        var (from, to) = (request.From.GetValueOrDefault(), request.To.GetValueOrDefault());
        return new BoardResponse(
            await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await CallsIn(from, to).Select(CallResponse.Projection).ToListAsync(cancellationToken),
            await db.Closures.AsNoTracking()
                .Where(closure => closure.From < to && closure.To > from)
                .OrderBy(closure => closure.From)
                .Select(closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason))
                .ToListAsync(cancellationToken),
            await TidesAround(from, to).ToListAsync(cancellationToken),
            await db.Rules.AsNoTracking()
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

    /// <summary>The calls without a valid plan, and the planned ones whose visit with both transits is partly in the period.</summary>
    private IQueryable<ShipCall> CallsIn(DateTimeOffset from, DateTimeOffset to) => db.Calls.AsNoTracking()
        .Select(call => new
        {
            Call = call,
            Transit = db.Rules
                .Where(rules => rules.ValidFrom <= call.PlannedArrival)
                .OrderByDescending(rules => rules.ValidFrom)
                .Select(rules => rules.Transit)
                .FirstOrDefault(),
        })
        .Where(entry =>
            entry.Call.Status == CallStatus.Waiting
            || entry.Call.Status == CallStatus.NeedsReplan
            || (entry.Call.Status == CallStatus.Planned
                && entry.Call.PlannedArrival - entry.Transit < to
                && entry.Call.PlannedArrival!.Value.AddMinutes(entry.Call.StayMinutes) + entry.Transit > from))
        .Select(entry => entry.Call)
        .OrderBy(call => call.RequestedArrival)
        .ThenBy(call => call.PublicId);

    /// <summary>The points in the period and the nearest one on each side.</summary>
    private IQueryable<TidePoint> TidesAround(DateTimeOffset from, DateTimeOffset to) => db.Tides.AsNoTracking()
        .Where(point =>
            point.At >= (db.Tides.Where(earlier => earlier.At < from).Max(earlier => (DateTimeOffset?)earlier.At) ?? from)
            && point.At <= (db.Tides.Where(later => later.At >= to).Min(later => (DateTimeOffset?)later.At) ?? to))
        .OrderBy(point => point.At);
}

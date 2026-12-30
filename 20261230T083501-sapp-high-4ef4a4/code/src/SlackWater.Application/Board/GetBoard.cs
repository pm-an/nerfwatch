using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Board;

public sealed record GetBoardQuery(DateTimeOffset From, DateTimeOffset To);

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
    private static readonly TimeSpan LongestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator()
    {
        RuleFor(query => query.From).LessThan(query => query.To).WithMessage(ErrorTexts.StartNotBeforeEnd);
        RuleFor(query => query.To).Must((query, to) => to - query.From <= LongestPeriod).WithMessage(ErrorTexts.PeriodTooLong);
    }
}

internal sealed class GetBoardHandler(IHarbourDb db) : IHandler<GetBoardQuery, BoardResponse>
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery request, CancellationToken cancellationToken)
    {
        var (from, to) = request;
        return new BoardResponse(
            await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await db.Calls.WithoutPlan()
                .Union(db.PlannedDuring(from, to))
                .AsNoTracking()
                .OrderBy(call => call.RequestedArrival)
                .ThenBy(call => call.Id)
                .Select(CallResponse.Projection)
                .ToListAsync(cancellationToken),
            await db.Closures.AsNoTracking()
                .Where(closure => closure.From < to && closure.To > from)
                .OrderBy(closure => closure.From)
                .Select(closure => new ClosureResponse(closure.Id, closure.From, closure.To, closure.Reason))
                .ToListAsync(cancellationToken),
            await LoadTidesAsync(from, to, cancellationToken),
            await LoadRulesAsync(cancellationToken));
    }

    private Task<List<TidePoint>> LoadTidesAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        db.Tides.AsNoTracking()
            .Where(point => point.At >= (db.Tides.Where(other => other.At < from).Max(other => (DateTimeOffset?)other.At) ?? from))
            .Where(point => point.At <= (db.Tides.Where(other => other.At >= to).Min(other => (DateTimeOffset?)other.At) ?? to))
            .OrderBy(point => point.At)
            .ToListAsync(cancellationToken);

    private async Task<List<RulesResponse>> LoadRulesAsync(CancellationToken cancellationToken) =>
        await db.Rules.AsNoTracking()
            .OrderBy(version => version.ValidFrom)
            .Select(version => new RulesResponse(
                version.ValidFrom,
                version.ChannelDepth,
                version.UnderKeelClearance,
                version.BerthClearance,
                (int)version.Turnaround.TotalMinutes,
                (int)version.Transit.TotalMinutes))
            .ToListAsync(cancellationToken);
}

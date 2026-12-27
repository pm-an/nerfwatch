using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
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

public sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    private static readonly TimeSpan LongestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator()
    {
        // A missing start or end arrives as the first moment of the calendar and fails one of these.
        RuleFor(query => query.From).LessThan(query => query.To).WithMessage(ErrorTexts.StartNotBeforeEnd);
        RuleFor(query => query.To).Must((query, to) => to - query.From <= LongestPeriod).WithMessage(ErrorTexts.PeriodTooLong);
    }
}

public sealed class GetBoardHandler(IHarbourDb db, IValidator<GetBoardQuery> validator)
    : ValidatedHandler<GetBoardQuery, BoardResponse>(validator)
{
    protected override async Task<Result<BoardResponse>> ExecuteAsync(GetBoardQuery request, CancellationToken cancellationToken)
    {
        var (from, to) = request;
        var rules = await db.HarbourRules.AsNoTracking().OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);
        return new Success<BoardResponse>(new BoardResponse(
            await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await ReadCallsAsync(rules, from, to, cancellationToken),
            await db.Closures
                .Where(closure => closure.From < to && closure.To > from)
                .OrderBy(closure => closure.From)
                .Select(closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason))
                .ToListAsync(cancellationToken),
            await ReadTidesAsync(from, to, cancellationToken),
            [.. rules.Select(version => new RulesResponse(
                version.ValidFrom,
                version.ChannelDepth,
                version.UnderKeelClearance,
                version.BerthClearance,
                (int)version.Turnaround.TotalMinutes,
                (int)version.Transit.TotalMinutes))]));
    }

    private async Task<IReadOnlyList<CallResponse>> ReadCallsAsync(
        List<HarbourRules> rules, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var calls = db.Calls.AsNoTracking();
        var shown = await calls.WithoutPlan().Select(CallResponse.Projection).ToListAsync(cancellationToken);
        var planned = await calls.PlannedNear(rules, from, to).Select(CallResponse.Projection).ToListAsync(cancellationToken);
        shown.AddRange(planned.Where(call => call is { PlannedBerth: { } berth, PlannedArrival: { } arrival }
            && HarbourTraffic.IsInPeriod(rules, new PlannedStay(call.Id, berth, arrival, TimeSpan.FromMinutes(call.StayMinutes)), from, to)));
        return [.. shown.OrderBy(call => call.RequestedArrival).ThenBy(call => call.Id)];
    }

    /// <summary>The points in the period and the nearest one on each side, so that the curve can be drawn to both edges.</summary>
    private Task<List<TidePoint>> ReadTidesAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var tides = db.TidePoints.AsNoTracking();
        return tides
            .Where(point => !tides.Any(other => other.At < from && other.At > point.At))
            .Where(point => !tides.Any(other => other.At >= to && other.At < point.At))
            .OrderBy(point => point.At)
            .ToListAsync(cancellationToken);
    }
}

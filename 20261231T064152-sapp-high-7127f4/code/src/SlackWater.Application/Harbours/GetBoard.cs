using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Harbours;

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
    private static readonly TimeSpan LongestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator()
    {
        RuleFor(query => query.From).NotNull();
        RuleFor(query => query.To).NotNull();
        RuleFor(query => query.From).LessThan(query => query.To).WithMessage(ErrorTexts.StartNotBeforeEnd);
        RuleFor(query => query.To).Must((query, to) => !(to - query.From > LongestPeriod)).WithMessage(ErrorTexts.PeriodTooLong);
    }
}

internal sealed class GetBoardHandler(IHarbourDb db) : IHandler<GetBoardQuery, BoardResponse>
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery request, CancellationToken cancellationToken)
    {
        var period = new Period(request.From.GetValueOrDefault(), request.To.GetValueOrDefault());
        return new BoardResponse(
            await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await db.ToBePlanned()
                .Union(db.PlannedIn(period))
                .OrderBy(call => call.RequestedArrival)
                .ThenBy(call => call.Id)
                .Select(CallResponse.Projection)
                .ToListAsync(cancellationToken),
            await db.ClosuresIn(period)
                .Select(closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason))
                .ToListAsync(cancellationToken),
            await db.TidesAround(period).AsNoTracking().ToListAsync(cancellationToken),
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
}

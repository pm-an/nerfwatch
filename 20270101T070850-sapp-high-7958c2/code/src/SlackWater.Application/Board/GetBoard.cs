using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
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
    int TransitMinutes)
{
    public static RulesResponse For(HarbourRules rules) => new(
        rules.ValidFrom,
        rules.ChannelDepth,
        rules.UnderKeelClearance,
        rules.BerthClearance,
        (int)rules.Turnaround.TotalMinutes,
        (int)rules.Transit.TotalMinutes);
}

internal sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    private static readonly TimeSpan _longestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator()
    {
        RuleFor(query => query.From).NotNull().WithMessage(ErrorTexts.PeriodMissing);
        RuleFor(query => query.To).NotNull().WithMessage(ErrorTexts.PeriodMissing);
        When(query => query.From is not null && query.To is not null, () =>
            RuleFor(query => query.From).Cascade(CascadeMode.Stop)
                .Must((query, from) => from < query.To).WithMessage(ErrorTexts.PeriodOrder)
                .Must((query, from) => query.To - from <= _longestPeriod).WithMessage(ErrorTexts.PeriodTooLong));
    }
}

internal sealed class GetBoardHandler(IHarbourDb db) : IHandler<GetBoardQuery, BoardResponse>
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery request, CancellationToken cancellationToken)
    {
        var period = new Period(request.From!.Value, request.To!.Value);
        var berths = await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);
        var rules = await db.Rules.InOrderAsync(cancellationToken);
        var toBePlanned = await db.Calls.AsNoTracking().ToBePlanned().Select(CallResponse.Projection).ToListAsync(cancellationToken);
        var nearby = await db.Calls.AsNoTracking()
            .PlannedDuring(period.WidenedBy(rules.LongestTransit()))
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        var closures = await db.Closures.AsNoTracking().Overlapping(period).ToListAsync(cancellationToken);
        var tides = await db.TidePoints.AsNoTracking().Around(period).ToListAsync(cancellationToken);

        var ruleBook = new RuleBook(rules);
        var planned = nearby.Where(call => ruleBook.TimesOf(call.PlannedStay!).Whole.Overlaps(period.Interval)).Select(CallResponse.For);
        return new BoardResponse(
            berths,
            [.. toBePlanned, .. planned],
            [.. closures.Select(ClosureResponse.For)],
            tides,
            [.. rules.Select(RulesResponse.For)]);
    }
}

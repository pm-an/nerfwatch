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
        RuleFor(query => query.From).ViewableTime();
        RuleFor(query => query.To).ViewableTime();
        When(query => query is { From: not null, To: not null }, () =>
        {
            RuleFor(query => query.From)
                .Must((query, from) => from < query.To)
                .WithMessage(ErrorTexts.StartBeforeEnd);
            RuleFor(query => query.To)
                .Must((query, to) => to - query.From <= LongestPeriod)
                .WithMessage(ErrorTexts.PeriodTooLong);
        });
    }
}

public sealed class GetBoardHandler(IHarbourDb db, IValidator<GetBoardQuery> validator)
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailure();
        }

        var period = new Interval(query.From!.Value.ToStored(), query.To!.Value.ToStored());
        var rules = await db.RulesAsync(cancellationToken);
        var closures = await db.ClosuresIn(period).ToListAsync(cancellationToken);
        return new BoardResponse(
            await db.BerthsAsync(cancellationToken),
            await CallsAsync(period, rules, cancellationToken),
            [.. closures.Select(ClosureResponse.Of)],
            await db.TidesAsync(period, cancellationToken),
            [.. rules.Select(ToResponse)]);
    }

    private static RulesResponse ToResponse(HarbourRules rules) => new(
        rules.ValidFrom,
        rules.ChannelDepth,
        rules.UnderKeelClearance,
        rules.BerthClearance,
        (int)rules.Turnaround.TotalMinutes,
        (int)rules.Transit.TotalMinutes);

    private static bool IsInView(ShipCall call, Interval period, IReadOnlyList<HarbourRules> rules)
    {
        var arrival = call.PlannedArrival!.Value;
        return VisitTimes.Of(arrival, call.Stay, RuleBook.InForce(rules, arrival).Transit).Whole.Overlaps(period);
    }

    private async Task<IReadOnlyList<CallResponse>> CallsAsync(
        Interval period, IReadOnlyList<HarbourRules> rules, CancellationToken cancellationToken)
    {
        var open = await db.OpenCalls().ToListAsync(cancellationToken);
        var planned = await db.PlannedIn(period, rules.LongestTransit()).AsNoTracking()
            .ToListAsync(cancellationToken);
        return
        [
            .. open.Concat(planned.Where(call => IsInView(call, period, rules)))
                .OrderBy(call => call.RequestedArrival)
                .ThenBy(call => call.VesselName, StringComparer.Ordinal)
                .Select(CallResponse.From),
        ];
    }
}

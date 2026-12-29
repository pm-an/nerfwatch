using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.Harbours;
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

public sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    private static readonly TimeSpan LongestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator()
    {
        RuleFor(query => query.From).NotNull();
        RuleFor(query => query.To).NotNull();
        RuleFor(query => query.From).LessThan(query => query.To).WithMessage(ErrorTexts.StartBeforeEnd);
        RuleFor(query => query.To)
            .Must((query, to) => to - query.From <= LongestPeriod)
            .When(query => query.From is not null && query.To is not null)
            .WithMessage(ErrorTexts.PeriodTooLong);
    }
}

public sealed class GetBoardHandler(ISlackWaterDb db, HarbourReader harbour) : IHandler<GetBoardQuery, BoardResponse>
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        var from = query.From.GetValueOrDefault();
        var to = query.To.GetValueOrDefault();
        var rules = await harbour.RulesAsync(cancellationToken);
        var closures = await harbour.ClosuresDuring(from, to)
            .Select(closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        return new BoardResponse(
            await harbour.BerthsAsync(cancellationToken),
            await CallsAsync(from, to, rules, cancellationToken),
            closures,
            await harbour.TidesAsync(from, to, cancellationToken),
            [.. rules.Select(ToResponse)]);
    }

    private static RulesResponse ToResponse(HarbourRules rules) => new(
        rules.ValidFrom,
        rules.ChannelDepth,
        rules.UnderKeelClearance,
        rules.BerthClearance,
        (int)rules.Turnaround.TotalMinutes,
        (int)rules.Transit.TotalMinutes);

    private async Task<List<CallResponse>> CallsAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        IReadOnlyList<HarbourRules> rules,
        CancellationToken cancellationToken)
    {
        var open = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.RequestedArrival)
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);
        var near = await harbour.PlannedNear(from, to, rules)
            .OrderBy(call => call.PlannedArrival)
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);
        var period = Period.Between(from, to);
        return [.. open, .. near.Where(call => IsInView(call, period, rules))];
    }

    private static bool IsInView(CallResponse call, Period period, IReadOnlyList<HarbourRules> rules) =>
        call.PlannedArrival is { } arrival
        && VisitTimes.At(arrival, TimeSpan.FromMinutes(call.StayMinutes), rules).Whole.Overlaps(period);
}

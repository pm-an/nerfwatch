using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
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
        When(query => query.From is not null && query.To is not null, () =>
        {
            RuleFor(query => query.From).LessThan(query => query.To).WithMessage(ErrorTexts.PeriodOrder);
            RuleFor(query => query.To).Must((query, to) => to - query.From <= LongestPeriod).WithMessage(ErrorTexts.PeriodLength);
        });
    }
}

public sealed class GetBoardHandler(ISlackWaterDb db, IValidator<GetBoardQuery> validator)
    : ValidatingHandler<GetBoardQuery, BoardResponse>(validator)
{
    protected override async Task<Result<BoardResponse>> ExecuteAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        var from = query.From!.Value;
        var to = query.To!.Value;
        var berths = await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);
        var calls = await db.Calls
            .AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan
                || (call.Status == CallStatus.Planned && call.VisitStart < to && call.VisitEnd > from))
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);
        var closures = await db.ClosuresOverlapping(from, to)
            .Select(closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        var tides = await db.TidesAroundAsync(from, to, cancellationToken);
        var rules = await db.Rules.AsNoTracking().OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);

        return new BoardResponse(berths, calls, closures, tides, [.. rules.Select(ToResponse)]);
    }

    private static RulesResponse ToResponse(HarbourRules rules) => new(
        rules.ValidFrom,
        rules.ChannelDepth,
        rules.UnderKeelClearance,
        rules.BerthClearance,
        (int)rules.Turnaround.TotalMinutes,
        (int)rules.Transit.TotalMinutes);
}

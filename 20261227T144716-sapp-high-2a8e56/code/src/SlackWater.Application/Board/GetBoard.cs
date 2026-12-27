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

public sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    private static readonly TimeSpan LongestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator()
    {
        RuleFor(query => query.From).LessThan(query => query.To).WithMessage(ValidationMessages.StartNotBeforeEnd);
        RuleFor(query => query.To).Must((query, to) => to - query.From <= LongestPeriod).WithMessage(ValidationMessages.PeriodTooLong);
    }
}

public sealed class GetBoardHandler(ISlackWaterDb db, IValidator<GetBoardQuery> validator)
{
    public async Task<Outcome<BoardResponse>> HandleAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        if (await validator.FindErrorsAsync(query, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var rules = await db.Rules.AsNoTracking().OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);
        return new BoardResponse(
            await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await FindCalls(query).ToListAsync(cancellationToken),
            await db.ClosuresDuring(query.From, query.To)
                .Select(closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason))
                .ToListAsync(cancellationToken),
            await db.TidesAround(query.From, query.To).AsNoTracking().ToListAsync(cancellationToken),
            [.. rules.Select(ToResponse)]);
    }

    private IQueryable<CallResponse> FindCalls(GetBoardQuery query)
    {
        var plannedIds = db.PlannedCallsDuring(query.From, query.To).Select(call => call.Id);
        return db.Calls
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan || plannedIds.Contains(call.Id))
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .Select(CallResponse.Projection);
    }

    private static RulesResponse ToResponse(HarbourRules rules) => new(
        rules.ValidFrom,
        rules.ChannelDepth,
        rules.UnderKeelClearance,
        rules.BerthClearance,
        (int)rules.Turnaround.TotalMinutes,
        (int)rules.Transit.TotalMinutes);
}

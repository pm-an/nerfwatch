using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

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
        RuleFor(query => query.From).NotNull().WithMessage(Messages.MissingTime);
        RuleFor(query => query.To).NotNull().WithMessage(Messages.MissingTime);
        When(query => query.From is not null && query.To is not null, () =>
        {
            RuleFor(query => query.From).LessThan(query => query.To).WithMessage(Messages.StartNotBeforeEnd);
            RuleFor(query => query.To)
                .Must((query, to) => to - query.From <= LongestPeriod)
                .WithMessage(Messages.PeriodTooLong);
        });
    }
}

public sealed class GetBoardHandler(IHarbourDb db, HarbourReader reader, IValidator<GetBoardQuery> validator)
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        if (await validator.FailureAsync(query, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var from = query.From!.Value;
        var to = query.To!.Value;
        var calls = await db.Calls.AsNoTracking()
            .Where(ShipCall.OnBoard(from, to))
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);
        var closures = await db.Closures.AsNoTracking()
            .Where(closure => closure.From < to && closure.To > from)
            .OrderBy(closure => closure.From)
            .Select(ClosureResponse.Projection)
            .ToListAsync(cancellationToken);
        var rules = await reader.RulesAsync(cancellationToken);
        return new BoardResponse(
            await reader.BerthsAsync(cancellationToken),
            calls,
            closures,
            await reader.TidesAsync(from, to, cancellationToken),
            [.. rules.Select(Describe)]);
    }

    private static RulesResponse Describe(HarbourRules rules) => new(
        rules.ValidFrom,
        rules.ChannelDepth,
        rules.UnderKeelClearance,
        rules.BerthClearance,
        (int)rules.Turnaround.TotalMinutes,
        (int)rules.Transit.TotalMinutes);
}

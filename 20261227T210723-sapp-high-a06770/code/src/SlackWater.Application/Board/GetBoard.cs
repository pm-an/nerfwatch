using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Data;
using SlackWater.Application.Results;
using SlackWater.Domain;

namespace SlackWater.Application.Board;

public sealed record GetBoardQuery(DateTimeOffset? From, DateTimeOffset? To);

public sealed record RulesResponse(
    DateTimeOffset ValidFrom,
    decimal ChannelDepth,
    decimal UnderKeelClearance,
    decimal BerthClearance,
    int TurnaroundMinutes,
    int TransitMinutes)
{
    public static RulesResponse Of(HarbourRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return new(
            rules.ValidFrom, rules.ChannelDepth, rules.UnderKeelClearance, rules.BerthClearance,
            (int)rules.Turnaround.TotalMinutes, (int)rules.Transit.TotalMinutes);
    }
}

public sealed record BoardResponse(
    IReadOnlyList<Berth> Berths,
    IReadOnlyList<CallResponse> Calls,
    IReadOnlyList<ClosureResponse> Closures,
    IReadOnlyList<TidePoint> Tides,
    IReadOnlyList<RulesResponse> Rules);

public sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    public GetBoardValidator()
    {
        RuleFor(query => query.From).NotNull().WithMessage(Messages.NotATime);
        RuleFor(query => query.To).NotNull().WithMessage(Messages.NotATime);
        When(query => query is { From: not null, To: not null }, () =>
        {
            RuleFor(query => query.To).GreaterThan(query => query.From).WithMessage(Messages.PeriodBackwards);
            RuleFor(query => query)
                .Must(query => query.To - query.From <= TimeSpan.FromDays(31))
                .WithName(nameof(GetBoardQuery.To))
                .WithMessage(Messages.PeriodTooLong);
        });
    }
}

public sealed class GetBoardHandler(IValidator<GetBoardQuery> validator, IHarbourDb db, HarbourReader reader)
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (await validator.CheckAsync(query, cancellationToken) is { } failure)
        {
            return failure;
        }

        var window = new TimeWindow(query.From!.Value, query.To!.Value);
        var rules = await reader.RulesAsync(cancellationToken);
        var waiting = db.Calls.Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan);
        var calls = await waiting.AsNoTracking()
            .Concat(reader.PlannedWithin(window, rules).AsNoTracking())
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);
        return new BoardResponse(
            await reader.BerthsAsync(cancellationToken),
            calls,
            await reader.ClosuresWithin(window).Select(ClosureResponse.Projection).ToListAsync(cancellationToken),
            await reader.TidesAsync(window, cancellationToken),
            [.. rules.Select(RulesResponse.Of)]);
    }
}

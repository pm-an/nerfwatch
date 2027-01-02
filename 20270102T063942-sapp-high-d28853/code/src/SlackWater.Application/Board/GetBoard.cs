using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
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
    public GetBoardValidator()
    {
        RuleFor(query => query.From).NotNull().LessThan(query => query.To);
        RuleFor(query => query.To).NotNull();
        RuleFor(query => query.To - query.From)
            .LessThanOrEqualTo(TimeSpan.FromDays(31))
            .WithMessage(ErrorTexts.PeriodTooLong);
    }
}

public sealed class GetBoardHandler(ISlackWaterDb db, IValidator<GetBoardQuery> validator)
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (await validator.FailureForAsync(query, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var from = query.From!.Value.ToUniversalTime();
        var to = query.To!.Value.ToUniversalTime();
        var berths = await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);
        var calls = await CallsAsync(from, to, cancellationToken);
        var closures = await db.Closures
            .Where(closure => closure.From < to && closure.To > from)
            .OrderBy(closure => closure.From)
            .Select(closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        var tides = await db.Tides.AsNoTracking().Around(from, to).ToListAsync(cancellationToken);
        var rules = await RulesAsync(cancellationToken);
        return new BoardResponse(berths, calls, closures, tides, rules);
    }

    private async Task<List<CallResponse>> CallsAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting
                || call.Status == CallStatus.NeedsReplan
                || (call.Status == CallStatus.Planned && db.Rules
                    .Where(rule => rule.ValidFrom <= call.PlannedArrival)
                    .OrderByDescending(rule => rule.ValidFrom)
                    .Take(1)
                    .Any(rule => call.PlannedArrival!.Value - rule.Transit < to
                        && call.PlannedArrival!.Value + call.Stay + rule.Transit > from)))
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);

    private async Task<List<RulesResponse>> RulesAsync(CancellationToken cancellationToken) =>
        await db.Rules
            .OrderBy(rule => rule.ValidFrom)
            .Select(rule => new RulesResponse(
                rule.ValidFrom,
                rule.ChannelDepth,
                rule.UnderKeelClearance,
                rule.BerthClearance,
                (int)rule.Turnaround.TotalMinutes,
                (int)rule.Transit.TotalMinutes))
            .ToListAsync(cancellationToken);
}

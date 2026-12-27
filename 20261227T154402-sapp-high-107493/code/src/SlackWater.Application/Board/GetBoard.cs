using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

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

internal sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    private static readonly TimeSpan LongestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator()
    {
        RuleFor(query => query.From).LessThan(query => query.To);
        RuleFor(query => query.To)
            .Must((query, to) => to - query.From <= LongestPeriod)
            .WithMessage(ErrorTexts.PeriodTooLong);
    }
}

public sealed class GetBoardHandler(ISlackWaterDb db, IValidator<GetBoardQuery> validator)
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return Failures.Invalid(validation);
        }

        var berths = await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);
        var rules = await db.Rules.AsNoTracking().OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);
        var calls = await CallsAsync(query, rules[0].Transit, cancellationToken);
        var closures = await db.Closures.AsNoTracking()
            .Where(closure => closure.From < query.To && closure.To > query.From)
            .OrderBy(closure => closure.From)
            .Select(ClosureResponse.Projection)
            .ToListAsync(cancellationToken);
        var tides = await db.TidesAroundAsync(query.From, query.To, cancellationToken);

        return new BoardResponse(berths, calls, closures, tides, [.. rules.Select(ToResponse)]);
    }

    /// <summary>Open calls, and planned ones whose visit, transits included, overlaps the period.</summary>
    private Task<List<CallResponse>> CallsAsync(
        GetBoardQuery query,
        TimeSpan firstTransit,
        CancellationToken cancellationToken) =>
        db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan
                || (call.Status == CallStatus.Planned && db.Rules
                    .Where(version => version.ValidFrom <= call.PlannedArrival)
                    .OrderByDescending(version => version.ValidFrom)
                    .Select(version => (TimeSpan?)version.Transit)
                    .Take(1)
                    .DefaultIfEmpty()
                    .Any(transit => call.PlannedArrival!.Value - (transit ?? firstTransit) < query.To
                        && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) + (transit ?? firstTransit) > query.From)))
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);

    private static RulesResponse ToResponse(HarbourRules rules) => new(
        rules.ValidFrom,
        rules.ChannelDepth,
        rules.UnderKeelClearance,
        rules.BerthClearance,
        (int)rules.Turnaround.TotalMinutes,
        (int)rules.Transit.TotalMinutes);
}

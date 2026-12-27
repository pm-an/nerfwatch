using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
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
            RuleFor(query => query.From).Must((query, from) => from < query.To).WithMessage(ErrorTexts.StartBeforeEnd);
            RuleFor(query => query.To).Must((query, to) => to - query.From <= LongestPeriod).WithMessage(ErrorTexts.PeriodTooLong);
        });
    }
}

public sealed class GetBoardHandler(IValidator<GetBoardQuery> validator, IHarbourDbContext db, HarbourReader harbour)
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailure();
        }

        var (from, to) = (query.From!.Value, query.To!.Value);
        var rules = await harbour.RulesAsync(cancellationToken);
        var berths = await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);
        var closures = await db.Closures.AsNoTracking()
            .Where(closure => closure.From < to && closure.To > from)
            .OrderBy(closure => closure.From)
            .Select(ClosureResponse.Projection)
            .ToListAsync(cancellationToken);
        return new BoardResponse(
            berths,
            await CallsAsync(rules, from, to, cancellationToken),
            closures,
            await harbour.TidesAsync(from, to, cancellationToken),
            [.. rules.Select(ToResponse)]);
    }

    private async Task<IReadOnlyList<CallResponse>> CallsAsync(
        IReadOnlyList<HarbourRules> rules, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var transit = rules.Max(version => version.Transit);
        var (start, end) = (from.Shift(-transit), to.Shift(transit));
        var calls = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting
                || call.Status == CallStatus.NeedsReplan
                || (call.Status == CallStatus.Planned && call.PlannedArrival < end && call.PlannedDeparture > start))
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);

        // The database narrows down with the longest transit; each stay then counts with its own.
        return [.. calls.Where(call => call.Status != CallStatus.Planned || PlannedStays.VisitOverlaps(rules, ToStay(call), from, to))];
    }

    private static PlannedStay ToStay(CallResponse call) =>
        new(call.Id, call.PlannedBerth!, call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes));

    private static RulesResponse ToResponse(HarbourRules rules) => new(
        rules.ValidFrom,
        rules.ChannelDepth,
        rules.UnderKeelClearance,
        rules.BerthClearance,
        (int)rules.Turnaround.TotalMinutes,
        (int)rules.Transit.TotalMinutes);
}

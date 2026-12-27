using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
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

internal sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    private static readonly TimeSpan LongestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator()
    {
        RuleFor(query => query.From).NotNull();
        RuleFor(query => query.To).NotNull();
        RuleFor(query => query.From).LessThan(query => query.To).WithMessage(ErrorMessages.StartBeforeEnd)
            .When(query => query.From is not null && query.To is not null);
        RuleFor(query => query.To).Must((query, to) => !(to - query.From > LongestPeriod)).WithMessage(ErrorMessages.PeriodTooLong);
    }
}

public sealed class GetBoardHandler(ISlackWaterDb db, HarbourReader harbour, IValidator<GetBoardQuery> validator)
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return Failure.Invalid(validation);
        }

        var (from, to) = (query.From!.Value, query.To!.Value);
        var rules = await db.Rules.AsNoTracking().OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);
        var berths = await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);
        var closures = await db.Closures.AsNoTracking()
            .Where(closure => closure.From < to && closure.To > from)
            .OrderBy(closure => closure.From)
            .Select(ClosureResponse.Projection)
            .ToListAsync(cancellationToken);
        return new BoardResponse(
            berths,
            await ReadCallsAsync(new Timetable(rules), from, to, cancellationToken),
            closures,
            await harbour.TidesAroundAsync(from, to, cancellationToken),
            [.. rules.Select(ToResponse)]);
    }

    private async Task<CallResponse[]> ReadCallsAsync(Timetable timetable, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var earliest = from.Shift(-timetable.LongestTransit);
        var latest = to.Shift(timetable.LongestTransit);
        var calls = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Waiting
                || call.Status == CallStatus.NeedsReplan
                || (call.Status == CallStatus.Planned && call.PlannedArrival < latest && call.PlannedDeparture > earliest))
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);

        // The query is wide by the longest transit; which one applies depends on the arrival.
        return
        [
            .. calls.Where(call => call.Status != CallStatus.Planned
                || timetable.VisitOverlaps(call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes), from, to)),
        ];
    }

    private static RulesResponse ToResponse(HarbourRules rules) => new(
        rules.ValidFrom,
        rules.ChannelDepth,
        rules.UnderKeelClearance,
        rules.BerthClearance,
        (int)rules.Turnaround.TotalMinutes,
        (int)rules.Transit.TotalMinutes);
}

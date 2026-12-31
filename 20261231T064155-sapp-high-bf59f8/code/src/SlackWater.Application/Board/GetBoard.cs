using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Application.Results;
using SlackWater.Domain;

namespace SlackWater.Application.Board;

public sealed record GetBoardQuery(DateTimeOffset? From, DateTimeOffset? To);

public sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    private static readonly TimeSpan LongestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator()
    {
        RuleFor(query => query.From).NotNull();
        RuleFor(query => query.To).NotNull();
        RuleFor(query => query.From)
            .Must((query, from) => from < query.To).WithMessage(ErrorTexts.StartNotBeforeEnd)
            .Must((query, from) => query.To - from <= LongestPeriod).WithMessage(ErrorTexts.PeriodTooLong)
            .When(query => query.From is not null && query.To is not null);
    }
}

public sealed class GetBoardHandler(IValidator<GetBoardQuery> validator, IHarbourDb db)
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        if (await validator.FailureAsync(query, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var (from, to) = (query.From!.Value, query.To!.Value);
        var berths = await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);
        var rules = await db.Rules.AsNoTracking().OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);
        var calls = await CallsAsync(rules, from, to, cancellationToken);
        var closures = await db.Closures.AsNoTracking()
            .Where(closure => closure.From < to && closure.To > from)
            .OrderBy(closure => closure.From)
            .Select(closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        var tides = await db.TidesAround(from, to).ToListAsync(cancellationToken);

        return new BoardResponse(berths, calls, closures, tides, [.. rules.Select(RulesResponse.From)]);
    }

    private async Task<IReadOnlyList<CallResponse>> CallsAsync(
        List<HarbourRules> rules, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var transit = rules.LongestTransit();
        var start = HarbourTimes.Shift(from, -transit);
        var end = HarbourTimes.Shift(to, transit);

        var open = db.Calls.Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan);
        var calls = await open.Union(db.Calls.PlannedBetween(start, end))
            .AsNoTracking()
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.PublicId)
            .ToListAsync(cancellationToken);

        // The database narrows down to the longest transit; each stay has the transit of its own arrival.
        return
        [
            .. calls
                .Where(call => call.Status != CallStatus.Planned || HarbourTimes.VisitOverlaps(call.ToPlannedStay(), rules, from, to))
                .Select(CallResponse.From),
        ];
    }
}

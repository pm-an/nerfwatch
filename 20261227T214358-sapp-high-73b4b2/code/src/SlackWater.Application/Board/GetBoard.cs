using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Application.Persistence;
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
    private const string PeriodRule = "'To' must be after 'From' and at most 31 days later.";
    private static readonly TimeSpan LongestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator()
    {
        RuleFor(query => query.From).NotNull();
        RuleFor(query => query.To).NotNull();
        RuleFor(query => query.To)
            .Must((query, to) => to > query.From && to - query.From <= LongestPeriod)
            .When(query => query.From is not null && query.To is not null)
            .WithMessage(PeriodRule);
    }
}

public sealed class GetBoardHandler(IHarbourDbContext db, IValidator<GetBoardQuery> validator)
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return Failures.Invalid(validation);
        }

        var from = query.From!.Value.ToUniversalTime();
        var to = query.To!.Value.ToUniversalTime();
        var rules = await db.Rules.AsNoTracking()
            .OrderBy(version => version.ValidFrom)
            .Select(version => new RulesResponse(
                version.ValidFrom,
                version.ChannelDepth,
                version.UnderKeelClearance,
                version.BerthClearance,
                version.TurnaroundMinutes,
                version.TransitMinutes))
            .ToListAsync(cancellationToken);

        return Result.Success(new BoardResponse(
            await db.Berths.AsNoTracking().ToBerths().ToListAsync(cancellationToken),
            await CallsAsync(rules[0].ValidFrom, from, to, cancellationToken),
            await db.Closures.AsNoTracking()
                .Where(closure => closure.From < to && closure.To > from)
                .OrderBy(closure => closure.From)
                .Select(ClosureResponse.Projection)
                .ToListAsync(cancellationToken),
            await db.Tides.AsNoTracking().Around(from, to).ToListAsync(cancellationToken),
            rules));
    }

    private Task<List<CallResponse>> CallsAsync(
        DateTimeOffset firstVersion, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        db.Calls.AsNoTracking()
            .AwaitingPlan()
            .Concat(db.Calls.AsNoTracking().PlannedDuring(db.Rules, firstVersion, from, to))
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);
}

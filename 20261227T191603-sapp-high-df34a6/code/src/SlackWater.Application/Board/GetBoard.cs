using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.Harbours;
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
        RuleFor(query => query.From).LessThan(query => query.To).WithMessage(ErrorTexts.StartNotBeforeEnd);
        RuleFor(query => query.To)
            .Must((query, to) => to - query.From <= LongestPeriod)
            .WithMessage(ErrorTexts.PeriodTooLong);
    }
}

public sealed class GetBoardHandler(IHarbourDbContext db, HarbourReader reader, IValidator<GetBoardQuery> validator)
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        if (validator.FindProblems(query) is { } problems)
        {
            return problems;
        }

        var period = new Period(query.From, query.To);
        var rules = await db.Rules.AsNoTracking().OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);
        return new BoardResponse(
            await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            [.. await ReadOpenCallsAsync(cancellationToken), .. await ReadPlannedCallsAsync(period, rules, cancellationToken)],
            await reader.ClosuresIn(period)
                .Select(closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason))
                .ToListAsync(cancellationToken),
            await reader.TidesAround(period).ToListAsync(cancellationToken),
            [.. rules.Select(ToResponse)]);
    }

    private static RulesResponse ToResponse(HarbourRules version) => new(
        version.ValidFrom,
        version.ChannelDepth,
        version.UnderKeelClearance,
        version.BerthClearance,
        (int)version.Turnaround.TotalMinutes,
        (int)version.Transit.TotalMinutes);

    private Task<List<CallResponse>> ReadOpenCallsAsync(CancellationToken cancellationToken) =>
        reader.OpenCalls()
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);

    private async Task<IEnumerable<CallResponse>> ReadPlannedCallsAsync(
        Period period,
        List<HarbourRules> rules,
        CancellationToken cancellationToken)
    {
        var candidates = await reader.PlannedCallsPassing(period, rules).AsNoTracking().ToListAsync(cancellationToken);
        return candidates
            .Where(call => call.PlannedTimes(rules)?.Whole.Overlaps(period) == true)
            .Select(CallResponse.From);
    }
}

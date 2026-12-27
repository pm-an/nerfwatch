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
    int TransitMinutes)
{
    internal static RulesResponse Of(HarbourRules rules) => new(
        rules.ValidFrom,
        rules.ChannelDepth,
        rules.UnderKeelClearance,
        rules.BerthClearance,
        (int)rules.Turnaround.TotalMinutes,
        (int)rules.Transit.TotalMinutes);
}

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
        RuleFor(query => query.From).LessThan(query => query.To).WithMessage(InputTexts.PeriodOrder);
        RuleFor(query => query.To)
            .Must((query, to) => to - query.From <= LongestPeriod)
            .When(query => query.From < query.To)
            .WithMessage(InputTexts.PeriodTooLong);
    }
}

internal sealed class GetBoardHandler(ISlackWaterDb db, HarbourReader harbour) : IUseCase<GetBoardQuery, BoardResponse>
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery request, CancellationToken cancellationToken)
    {
        var (from, to) = request;
        var rules = await harbour.RulesAsync(cancellationToken);
        return new BoardResponse(
            await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await CallsAsync(from, to, rules, cancellationToken),
            await harbour.ClosuresIn(from, to)
                .Select(closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason))
                .ToListAsync(cancellationToken),
            await harbour.TidesAround(from, to).ToListAsync(cancellationToken),
            rules.ConvertAll(RulesResponse.Of));
    }

    private async Task<IReadOnlyList<CallResponse>> CallsAsync(
        DateTimeOffset from, DateTimeOffset to, IReadOnlyList<HarbourRules> rules, CancellationToken cancellationToken)
    {
        var calls = await db.Calls
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .Concat(harbour.PlannedAround(from, to, rules))
            .AsNoTracking()
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.PublicId)
            .ToListAsync(cancellationToken);
        var period = Period.Between(from, to);
        return
        [
            .. calls
                .Where(call => call.Status != CallStatus.Planned || call.PassageUnder(rules)?.Whole.Overlaps(period) == true)
                .Select(CallResponse.From),
        ];
    }
}

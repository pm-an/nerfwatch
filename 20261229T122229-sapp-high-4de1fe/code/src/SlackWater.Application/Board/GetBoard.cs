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

internal sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    private static readonly TimeSpan LongestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator()
    {
        RuleFor(query => query.From).NotNull();
        RuleFor(query => query.To).NotNull().GreaterThan(query => query.From);
        RuleFor(query => query.To)
            .Must((query, to) => !(to - query.From > LongestPeriod)).WithMessage(Messages.PeriodTooLong);
    }
}

public sealed class GetBoardHandler(IValidator<GetBoardQuery> validator, IHarbourStore store, HarbourReader reader)
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        if (await validator.FailureOfAsync(query, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var (from, to) = (query.From!.Value, query.To!.Value);
        var rules = await reader.RulesAsync(cancellationToken);
        var closures = await reader.Closures(from, to).Select(ClosureResponse.Projection).ToListAsync(cancellationToken);

        return new BoardResponse(
            await reader.BerthsAsync(cancellationToken),
            await CallsAsync(rules, from, to, cancellationToken),
            closures,
            await reader.TidesAsync(from, to, cancellationToken),
            [.. rules.Select(Response)]);
    }

    private async Task<IReadOnlyList<CallResponse>> CallsAsync(
        IReadOnlyList<HarbourRules> rules, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var margin = rules.Max(version => version.Transit);
        var open = store.Calls.Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan);
        var planned = store.Calls.Where(HarbourQueries.PlannedBetween(from.Shift(-margin), to.Shift(margin)));
        var calls = await open.Concat(planned)
            .AsNoTracking()
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);

        return [.. calls.Where(call => call.Status != CallStatus.Planned || IsInView(rules, call, from, to))];
    }

    private static bool IsInView(IReadOnlyList<HarbourRules> rules, CallResponse call, DateTimeOffset from, DateTimeOffset to)
    {
        var stay = new PlannedStay(call.Id, call.PlannedBerth!, call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes));
        return StayTiming.VisitOverlaps(rules, stay, from, to);
    }

    private static RulesResponse Response(HarbourRules rules) => new(
        rules.ValidFrom,
        rules.ChannelDepth,
        rules.UnderKeelClearance,
        rules.BerthClearance,
        (int)rules.Turnaround.TotalMinutes,
        (int)rules.Transit.TotalMinutes);
}

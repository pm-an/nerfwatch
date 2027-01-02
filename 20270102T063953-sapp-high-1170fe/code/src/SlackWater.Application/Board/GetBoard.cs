using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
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
        RuleFor(query => query.From).LessThan(query => query.To).WithMessage(InputErrors.PeriodBackwards);
        RuleFor(query => query.To)
            .Must((query, to) => to - query.From <= LongestPeriod)
            .WithMessage(InputErrors.PeriodTooLong);
    }
}

internal sealed class GetBoardHandler(IHarbourStore store, HarbourReader harbour) : IHandler<GetBoardQuery, BoardResponse>
{
    public async Task<Outcome<BoardResponse>> HandleAsync(GetBoardQuery request, CancellationToken cancellationToken)
    {
        var period = new Period(request.From, request.To);
        var rules = await store.Rules.AsNoTracking().OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);
        return new BoardResponse(
            await store.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await ReadCallsAsync(period, rules, cancellationToken),
            await harbour.ClosuresDuring(period).Select(ClosureResponse.Projection).ToListAsync(cancellationToken),
            await harbour.ReadTidesAsync(period, cancellationToken),
            [.. rules.Select(RulesResponse.Of)]);
    }

    private async Task<IReadOnlyList<CallResponse>> ReadCallsAsync(
        Period period, IReadOnlyList<HarbourRules> versions, CancellationToken cancellationToken)
    {
        var calls = await harbour.CallsToPlan
            .Union(harbour.PlannedCallsNear(period, versions))
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);
        var rules = new RuleBook(versions);
        return [.. calls.Where(call => call.Status != CallStatus.Planned || IsInHarbour(call, period, rules))];
    }

    private static bool IsInHarbour(CallResponse call, Period period, RuleBook rules) =>
        rules.TimesOf(call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes)).Whole.Overlaps(period);
}

using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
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

internal sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    private static readonly TimeSpan LongestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator()
    {
        RuleFor(query => query.From).SupportedTime();
        RuleFor(query => query.To).SupportedTime();
        RuleFor(query => query.From).LessThan(query => query.To).WithMessage(ErrorTexts.EndNotAfterStart);
        RuleFor(query => query.To)
            .Must((query, to) => to - query.From <= LongestPeriod).WithMessage(ErrorTexts.PeriodTooLong);
    }
}

internal sealed class GetBoardHandler(ISlackWaterDb db, HarbourReader harbour) : IRequestHandler<GetBoardQuery, BoardResponse>
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery request, CancellationToken cancellationToken)
    {
        var period = new Period(request.From, request.To);
        var rules = await harbour.ReadRulesAsync(cancellationToken);
        return new BoardResponse(
            await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await ReadCallsAsync(period, rules, cancellationToken),
            await harbour.ClosuresDuring(period).Select(ClosureResponse.Projection).ToListAsync(cancellationToken),
            await harbour.ReadTidesAsync(period, cancellationToken),
            [.. rules.Select(version => new RulesResponse(
                version.ValidFrom,
                version.ChannelDepth,
                version.UnderKeelClearance,
                version.BerthClearance,
                (int)version.Turnaround.TotalMinutes,
                (int)version.Transit.TotalMinutes))]);
    }

    private async Task<List<CallResponse>> ReadCallsAsync(
        Period period,
        List<HarbourRules> rules,
        CancellationToken cancellationToken)
    {
        var transit = HarbourReader.LongestTransit(rules);
        var calls = await db.Calls
            .AsNoTracking()
            .Where(CallQueries.NeedsPlan)
            .Concat(harbour.PlannedStaysDuring(new Period(period.From - transit, period.To + transit)))
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);

        // The query knows only the longest transit. The rules at each arrival decide about the ships at the edges.
        return [.. calls
            .Where(call => call.Status != CallStatus.Planned
                || (call.PlannedArrival is { } arrival
                    && VisitTimes.At(arrival, TimeSpan.FromMinutes(call.StayMinutes), rules.InForceAt(arrival)).Whole.Overlaps(period)))
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id)];
    }
}

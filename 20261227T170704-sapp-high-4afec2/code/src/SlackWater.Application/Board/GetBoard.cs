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
        RuleFor(query => query.From).LessThan(query => query.To).WithMessage(ErrorTexts.PeriodReversed);
        RuleFor(query => query.To).Must((query, to) => to - query.From <= LongestPeriod).WithMessage(ErrorTexts.PeriodTooLong);
    }
}

internal sealed class GetBoardHandler(IHarbourStore store) : IRequestHandler<GetBoardQuery, BoardResponse>
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery request, CancellationToken cancellationToken)
    {
        var (from, to) = (request.From, request.To);
        var planned = store.PlannedDuring(from, to).Select(call => call.Id);
        return new BoardResponse(
            await store.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken),
            await store.Calls.AsNoTracking()
                .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan || planned.Contains(call.Id))
                .OrderBy(call => call.RequestedArrival)
                .ThenBy(call => call.Id)
                .Select(call => CallResponse.From(call))
                .ToListAsync(cancellationToken),
            await store.ClosuresDuring(from, to)
                .Select(closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason))
                .ToListAsync(cancellationToken),
            await store.TidesAround(from, to).AsNoTracking().ToListAsync(cancellationToken),
            await store.Rules
                .OrderBy(version => version.ValidFrom)
                .Select(version => new RulesResponse(
                    version.ValidFrom,
                    version.ChannelDepth,
                    version.UnderKeelClearance,
                    version.BerthClearance,
                    (int)version.Turnaround.TotalMinutes,
                    (int)version.Transit.TotalMinutes))
                .ToListAsync(cancellationToken));
    }
}

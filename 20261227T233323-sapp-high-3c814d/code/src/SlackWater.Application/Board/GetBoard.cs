using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Board;

public sealed record GetBoardQuery(DateTimeOffset? From, DateTimeOffset? To);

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
        RuleFor(query => query)
            .Must(query => query.From < query.To).WithName(nameof(GetBoardQuery.From)).WithMessage(ErrorTexts.StartNotBeforeEnd)
            .Must(query => query.To - query.From <= LongestPeriod).WithName(nameof(GetBoardQuery.To)).WithMessage(ErrorTexts.PeriodTooLong)
            .When(query => query.From is not null && query.To is not null);
    }
}

public sealed class GetBoardHandler(ISlackWaterDb db, HarbourReader reader, IValidator<GetBoardQuery> validator)
{
    public async Task<Result<BoardResponse>> HandleAsync(GetBoardQuery query, CancellationToken cancellationToken)
    {
        if (validator.Failure(query) is { } invalid)
        {
            return invalid;
        }

        var (from, to) = (query.From!.Value, query.To!.Value);
        var rules = await reader.RulesAsync(cancellationToken);
        var closures = await reader.ClosuresAsync(from, to, cancellationToken);

        return new BoardResponse(
            await reader.BerthsAsync(cancellationToken),
            await CallsAsync(from, to, rules, cancellationToken),
            [.. closures.Select(ClosureResponse.Of)],
            await reader.TidesAsync(from, to, cancellationToken),
            [.. rules.Select(RulesResponse.Of)]);
    }

    private async Task<List<CallResponse>> CallsAsync(
        DateTimeOffset from, DateTimeOffset to, IReadOnlyList<HarbourRules> rules, CancellationToken cancellationToken)
    {
        var open = db.Calls.Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan);
        var calls = await open
            .Concat(reader.PlannedNear(from, to, HarbourReader.Reach(rules)))
            .AsNoTracking()
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.PublicId)
            .Select(CallResponse.Projection)
            .ToListAsync(cancellationToken);

        // The query is generous; each stay's own transit time decides.
        return calls.FindAll(call => call.Status != CallStatus.Planned || HarbourTimes.VisitOverlaps(
            rules, HarbourReader.Stay(call.Id, call.PlannedBerth!, call.PlannedArrival!.Value, call.StayMinutes), from, to));
    }
}

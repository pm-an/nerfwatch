using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

public sealed record GetSuggestionQuery(Guid CallId);

public sealed class GetSuggestionHandler(ISlackWaterDb db, HarbourReader harbour, IVisitPlanner planner)
{
    private static readonly TimeSpan SearchSpan = TimeSpan.FromHours(48);

    public async Task<Result<SuggestionResponse>> HandleAsync(GetSuggestionQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var call = await db.Calls.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.PublicId == query.CallId, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound(ErrorTexts.CallNotFound);
        }

        var latestDeparture = call.RequestedArrival.Shift(SearchSpan + call.Stay);
        var state = await harbour.ReadAsync(call.RequestedArrival, latestDeparture, cancellationToken);
        var slot = planner.Suggest(state, call.ToVisit());
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

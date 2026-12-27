using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Domain;
using SlackWater.Domain.Planning;

namespace SlackWater.Application.Calls;

public sealed record GetSuggestionQuery(Guid CallId);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

public sealed class GetSuggestionHandler(ISlackWaterDb db, HarbourReader harbour, IVisitPlanner planner)
{
    public async Task<Result<SuggestionResponse>> HandleAsync(
        GetSuggestionQuery query,
        CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking()
            .SingleOrDefaultAsync(found => found.PublicId == query.CallId, cancellationToken);
        if (call is null)
        {
            return Failures.NotFound();
        }

        var visit = call.ToVisit();
        var lastDeparture = visit.RequestedArrival.Shift(ArrivalGrid.Span + visit.Stay);
        var state = await harbour.ReadAsync(visit.RequestedArrival, lastDeparture, cancellationToken);
        var slot = planner.Suggest(state, visit);
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

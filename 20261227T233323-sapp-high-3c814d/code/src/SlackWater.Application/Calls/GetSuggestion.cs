using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetSuggestionQuery(Guid CallId);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

public sealed class GetSuggestionHandler(ISlackWaterDb db, HarbourReader reader, IVisitPlanner planner)
{
    public async Task<Result<SuggestionResponse>> HandleAsync(GetSuggestionQuery query, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking().SingleOrDefaultAsync(call => call.PublicId == query.CallId, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound();
        }

        var visit = call.ToVisit();
        var latest = visit.RequestedArrival.Shift(ArrivalSteps.Horizon + visit.Stay);
        var slot = planner.Suggest(await reader.StateAsync(visit.RequestedArrival, latest, cancellationToken), visit);
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

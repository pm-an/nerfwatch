using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

public sealed class GetSuggestionHandler(ISlackWaterDb db, IVisitPlanner planner)
{
    public async Task<Outcome<SuggestionResponse>> HandleAsync(Guid callId, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking().SingleOrDefaultAsync(call => call.PublicId == callId, cancellationToken);
        if (call is null)
        {
            return new Failure.UnknownCall();
        }

        var visit = call.ToVisit();
        var latestEnd = visit.RequestedArrival.Shift(PlanningHorizon.Length + visit.Stay);
        var harbour = await db.LoadHarbourAsync(visit.RequestedArrival, latestEnd, cancellationToken);
        var slot = planner.Suggest(harbour, visit);
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

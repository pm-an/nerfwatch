using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Harbours;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record SuggestSlotQuery(Guid CallId);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

public sealed class SuggestSlotHandler(ISlackWaterDb db, HarbourReader harbour, IVisitPlanner planner)
    : IHandler<SuggestSlotQuery, SuggestionResponse>
{
    public async Task<Result<SuggestionResponse>> HandleAsync(SuggestSlotQuery query, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking()
            .SingleOrDefaultAsync(call => call.PublicId == query.CallId, cancellationToken);
        if (call is null)
        {
            return new Failure.NotFound(ErrorTexts.UnknownCall);
        }

        var visit = call.ToVisit();
        var state = await harbour.StateForArrivalsAsync(
            visit.RequestedArrival, visit.RequestedArrival, ArrivalSteps.Horizon + visit.Stay, cancellationToken);
        var slot = planner.Suggest(state, visit);
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

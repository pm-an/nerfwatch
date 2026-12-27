using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record SuggestSlotQuery(Guid CallId);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

internal sealed class SuggestSlotHandler(ISlackWaterDb db, HarbourReader harbour, IVisitPlanner planner)
    : IUseCase<SuggestSlotQuery, SuggestionResponse>
{
    public async Task<Result<SuggestionResponse>> HandleAsync(SuggestSlotQuery request, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking().SingleOrDefaultAsync(call => call.PublicId == request.CallId, cancellationToken);
        if (call is null)
        {
            return new UnknownCall();
        }

        var visit = call.ToVisit();
        var state = await harbour.StateAsync(
            visit.RequestedArrival, visit.RequestedArrival, ArrivalSteps.Window + visit.Stay, cancellationToken);
        return new SuggestionResponse(
            planner.Suggest(state, visit) is { } slot ? new SlotResponse(slot.BerthCode, slot.Arrival) : null);
    }
}

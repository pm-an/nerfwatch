using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetSuggestionQuery(Guid Id);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

public sealed class GetSuggestionHandler(ISlackWaterDb db, HarbourReader harbour, IVisitPlanner planner)
{
    public async Task<Result<SuggestionResponse>> HandleAsync(GetSuggestionQuery query, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking().SingleOrDefaultAsync(call => call.PublicId == query.Id, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound();
        }

        var requested = call.RequestedArrival;
        var state = await harbour.ReadAsync(requested, requested.Shift(ArrivalGrid.Horizon), call.Stay, [call.PublicId], cancellationToken);
        var slot = planner.Suggest(state, call.ToVisit());
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

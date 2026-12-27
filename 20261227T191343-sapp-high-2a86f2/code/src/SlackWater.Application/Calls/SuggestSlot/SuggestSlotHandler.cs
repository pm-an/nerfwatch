using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Calls.SuggestSlot;

internal sealed class SuggestSlotHandler(IHarbourDb db, IVisitPlanner planner) : IHandler<SuggestSlotQuery, SuggestionResponse>
{
    public async Task<Result<SuggestionResponse>> HandleAsync(SuggestSlotQuery request, CancellationToken cancellationToken)
    {
        var visit = await db.Calls
            .Where(call => call.PublicId == request.CallId)
            .Select(HarbourQueries.ToVisit)
            .SingleOrDefaultAsync(cancellationToken);
        if (visit is null)
        {
            return new Failure.NotFound(ErrorTexts.CallNotFound);
        }

        var slot = planner.Suggest(await db.LoadHarbourAsync(cancellationToken), visit);
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

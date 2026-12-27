using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Harbours;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

internal sealed class GetSuggestionHandler(IHarbourDb db, HarbourReader harbour, IVisitPlanner planner)
    : IHandler<GetSuggestionQuery, SuggestionResponse>
{
    public async Task<Result<SuggestionResponse>> HandleAsync(GetSuggestionQuery request, CancellationToken cancellationToken)
    {
        var visit = await db.Calls.AsNoTracking()
            .Where(call => call.PublicId == request.CallId)
            .Select(call => call.ToVisit())
            .SingleOrDefaultAsync(cancellationToken);
        if (visit is null)
        {
            return new Failure.NotFound();
        }

        var state = await harbour.ReadForSlotsAsync([visit], cancellationToken);
        var slot = planner.Suggest(state, visit);
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

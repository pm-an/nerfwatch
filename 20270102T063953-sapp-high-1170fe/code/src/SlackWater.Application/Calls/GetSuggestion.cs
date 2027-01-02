using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetSuggestionQuery(Guid CallId);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

internal sealed class GetSuggestionHandler(IHarbourStore store, HarbourReader harbour, IVisitPlanner planner)
    : IHandler<GetSuggestionQuery, SuggestionResponse>
{
    public async Task<Outcome<SuggestionResponse>> HandleAsync(GetSuggestionQuery request, CancellationToken cancellationToken)
    {
        var call = await store.Calls.AsNoTracking().SingleOrDefaultAsync(call => call.PublicId == request.CallId, cancellationToken);
        if (call is null)
        {
            return new Failure.NotFound();
        }

        var visit = call.ToVisit();
        var state = await harbour.ReadAsync(PlanningWindow.Of([visit]), cancellationToken);
        var slot = planner.Suggest(state, visit);
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

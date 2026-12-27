using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetSuggestionQuery(Guid CallId);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

internal sealed class GetSuggestionHandler(IHarbourStore store, IVisitPlanner planner)
    : IRequestHandler<GetSuggestionQuery, SuggestionResponse>
{
    public async Task<Result<SuggestionResponse>> HandleAsync(GetSuggestionQuery request, CancellationToken cancellationToken)
    {
        var call = await store.Calls.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.PublicId == request.CallId, cancellationToken);
        if (call is null)
        {
            return new NotFound(ErrorTexts.CallNotFound);
        }

        var latestDeparture = call.RequestedArrival.AddWithinCalendar(ArrivalWindow.Length + call.Stay);
        var state = await store.ReadStateAsync(call.RequestedArrival, latestDeparture, cancellationToken);
        var slot = planner.Suggest(state, call.ToVisit());
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

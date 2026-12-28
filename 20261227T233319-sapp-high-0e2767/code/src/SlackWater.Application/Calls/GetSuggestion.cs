using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetSuggestionQuery(Guid CallId);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

internal sealed class GetSuggestionHandler(ISlackWaterDb db, HarbourReader harbour, IVisitPlanner planner)
    : IRequestHandler<GetSuggestionQuery, SuggestionResponse>
{
    public async Task<Result<SuggestionResponse>> HandleAsync(GetSuggestionQuery request, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking().FirstOrDefaultAsync(call => call.PublicId == request.CallId, cancellationToken);
        if (call is null)
        {
            return new UnknownCall();
        }

        var visit = call.ToVisit();
        var state = await harbour.ReadStateAsync(SearchPeriod.Of(visit), cancellationToken);
        var slot = planner.Suggest(state, visit);
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

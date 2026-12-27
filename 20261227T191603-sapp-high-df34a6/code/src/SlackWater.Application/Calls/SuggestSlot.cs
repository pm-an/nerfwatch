using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Harbours;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record SuggestSlotQuery(Guid CallId);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

public sealed class SuggestSlotHandler(IHarbourDbContext db, HarbourReader reader, IVisitPlanner planner)
{
    public async Task<Result<SuggestionResponse>> HandleAsync(SuggestSlotQuery query, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.PublicId == query.CallId, cancellationToken);
        if (call is null)
        {
            return new NotFound(ErrorTexts.UnknownCall);
        }

        var state = await reader.ReadStateAsync(ArrivalSearch.PossibleStays(call.Visit), cancellationToken);
        var slot = planner.Suggest(state, call.Visit);
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

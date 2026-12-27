using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetSuggestionQuery(Guid CallId);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

public sealed class GetSuggestionHandler(IHarbourDb db, IVisitPlanner planner)
{
    public async Task<Result<SuggestionResponse>> HandleAsync(GetSuggestionQuery query, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking().SingleOrDefaultAsync(call => call.PublicId == query.CallId, cancellationToken);
        if (call is null)
        {
            return new Failed<SuggestionResponse>(new NotFound(ErrorTexts.UnknownCall));
        }

        var slot = planner.Suggest(await db.ReadStateAsync(cancellationToken), call.ToVisit());
        return new Success<SuggestionResponse>(new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival)));
    }
}

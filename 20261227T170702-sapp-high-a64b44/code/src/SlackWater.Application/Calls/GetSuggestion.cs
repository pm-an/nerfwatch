using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetSuggestionQuery(Guid CallId);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

internal sealed class GetSuggestionHandler(IHarbourDb db, HarbourReader harbour, IVisitPlanner planner)
    : IHandler<GetSuggestionQuery, SuggestionResponse>
{
    public async Task<Result<SuggestionResponse>> HandleAsync(GetSuggestionQuery request, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking().SingleOrDefaultAsync(call => call.PublicId == request.CallId, cancellationToken);
        if (call is null)
        {
            return new Failure.NotFound(ErrorTexts.CallNotFound);
        }

        var slot = planner.Suggest(await harbour.ReadAsync(cancellationToken), call.Visit);
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

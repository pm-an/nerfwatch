using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetSuggestionQuery(Guid Id);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

internal sealed class GetSuggestionHandler(IHarbourDb db, IVisitPlanner planner) : IHandler<GetSuggestionQuery, SuggestionResponse>
{
    public async Task<Result<SuggestionResponse>> HandleAsync(GetSuggestionQuery request, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking().SingleOrDefaultAsync(call => call.PublicId == request.Id, cancellationToken);
        if (call is null)
        {
            return new Failure.UnknownCall();
        }

        var slot = planner.Suggest(await db.ReadStateAsync(cancellationToken), call.ToVisit());
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

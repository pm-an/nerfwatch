using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

public sealed class GetSuggestionHandler(IHarbourDb db, IVisitPlanner planner)
{
    public async Task<Result<SuggestionResponse>> HandleAsync(Guid callId, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.PublicId == callId, cancellationToken);
        if (call is null)
        {
            return new Missing(ErrorTexts.UnknownCall);
        }

        var period = new Interval(
            call.RequestedArrival, call.RequestedArrival + VisitPlanner.SearchWindow + call.Stay);
        var state = await db.StateAsync(period, cancellationToken);
        var slot = planner.Suggest(state, call.ToVisit());
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

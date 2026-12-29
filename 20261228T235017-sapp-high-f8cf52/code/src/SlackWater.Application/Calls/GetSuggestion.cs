using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

public sealed class GetSuggestionHandler(IHarbourDb db, HarbourReader reader, IVisitPlanner planner)
{
    private static readonly TimeSpan SearchSpan = TimeSpan.FromHours(48);

    public async Task<Result<SuggestionResponse>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking().SingleOrDefaultAsync(item => item.PublicId == id, cancellationToken);
        if (call is null)
        {
            return Failure.UnknownCall();
        }

        var last = call.RequestedArrival.Shift(SearchSpan);
        var state = await reader.StateAsync(call.RequestedArrival, last, call.Stay, cancellationToken);
        var slot = planner.Suggest(state, call.ToVisit());
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }
}

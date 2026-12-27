using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Application.Persistence;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetSuggestionQuery(Guid CallId);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

public sealed class GetSuggestionHandler(IHarbourDbContext db, HarbourLoader harbour, IVisitPlanner planner)
{
    public async Task<Result<SuggestionResponse>> HandleAsync(GetSuggestionQuery query, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking().SingleOrDefaultAsync(c => c.PublicId == query.CallId, cancellationToken);
        if (call is null)
        {
            return Failures.CallNotFound;
        }

        var visit = call.ToVisit();
        var lastDeparture = Instants.Add(visit.RequestedArrival, ArrivalGrid.Horizon + visit.Stay);
        var state = await harbour.LoadAsync(visit.RequestedArrival, lastDeparture, [], cancellationToken);
        var slot = planner.Suggest(state, visit);
        return Result.Success(new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival)));
    }
}

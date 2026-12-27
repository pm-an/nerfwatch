using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Data;
using SlackWater.Application.Results;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetSuggestionQuery(Guid CallId);

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);

public sealed class GetSuggestionHandler(IHarbourDb db, HarbourReader reader, IVisitPlanner planner)
{
    public async Task<Result<SuggestionResponse>> HandleAsync(GetSuggestionQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var call = await db.Calls.AsNoTracking().SingleOrDefaultAsync(c => c.PublicId == query.CallId, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound();
        }

        var state = await reader.StateAsync([SuggestionSpan(call)], cancellationToken);
        var slot = planner.Suggest(state, call.ToVisit());
        return new SuggestionResponse(slot is null ? null : new SlotResponse(slot.BerthCode, slot.Arrival));
    }

    /// <summary>From the requested arrival to the end of the latest stay that may be suggested.</summary>
    internal static (DateTimeOffset Start, TimeSpan Length) SuggestionSpan(ShipCall call) =>
        (call.RequestedArrival, SuggestionWindow.Length + call.Stay);
}

using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Data;
using SlackWater.Application.Results;

namespace SlackWater.Application.Calls;

public sealed record GetCallHistoryQuery(Guid CallId);

public sealed class GetCallHistoryHandler(IHarbourDb db)
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(
        GetCallHistoryQuery query, CancellationToken cancellationToken)
    {
        var call = await db.Calls.AsNoTracking()
            .Where(call => call.PublicId == query.CallId)
            .Select(call => new
            {
                Events = call.Events
                    .OrderByDescending(entry => entry.At)
                    .ThenByDescending(entry => entry.Id)
                    .Select(entry => new EventResponse(entry.At, entry.Kind, entry.Details))
                    .ToList(),
            })
            .SingleOrDefaultAsync(cancellationToken);
        return call is null ? Failure.NotFound() : new Result<IReadOnlyList<EventResponse>>(call.Events);
    }
}

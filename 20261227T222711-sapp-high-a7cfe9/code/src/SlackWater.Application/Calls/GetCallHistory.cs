using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Common;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record GetCallHistoryQuery(Guid Id);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

public sealed class GetCallHistoryHandler(IHarbourDbContext db)
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(
        GetCallHistoryQuery query, CancellationToken cancellationToken)
    {
        var events = await db.CallEvents.AsNoTracking()
            .Where(line => line.Call!.PublicId == query.Id)
            .OrderByDescending(line => line.At)
            .ThenByDescending(line => line.Id)
            .Select(line => new EventResponse(line.At, line.Kind, line.Details))
            .ToListAsync(cancellationToken);

        // Every call has at least the event of its creation.
        return events.Count > 0 ? events : new Failure.NotFound(ErrorTexts.UnknownCall);
    }
}

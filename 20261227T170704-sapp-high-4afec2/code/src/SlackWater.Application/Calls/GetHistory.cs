using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

internal sealed class GetHistoryHandler(IHarbourStore store) : IRequestHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(GetHistoryQuery request, CancellationToken cancellationToken)
    {
        // Creating a call writes its first event, so a call without events does not exist.
        var events = await store.Calls.AsNoTracking()
            .Where(call => call.PublicId == request.CallId)
            .SelectMany(call => call.Events)
            .OrderByDescending(entry => entry.Id)
            .Select(entry => new EventResponse(entry.At, entry.Kind, entry.Details))
            .ToArrayAsync(cancellationToken);
        return events.Length > 0 ? events : new NotFound(ErrorTexts.CallNotFound);
    }
}

using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Calls;
using SlackWater.Application.Harbours;
using SlackWater.Application.Outbox;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

internal sealed class AddClosureHandler(IHarbourDb db, HarbourReader harbour, TimeProvider time)
    : IHandler<AddClosureCommand, AddClosureResponse>
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand request, CancellationToken cancellationToken)
    {
        var closure = new Closure(request.From, request.To, request.Reason);
        await using var change = await db.BeginChangeAsync(cancellationToken);
        var state = await harbour.ReadAsync(closure.From, closure.To, cancellationToken);
        var hit = state.StaysHitBy(closure).Select(stay => stay.CallId).ToList();
        var calls = await db.Calls
            .Where(call => hit.Contains(call.PublicId))
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);

        var now = time.GetUtcNow();
        var added = new HarbourClosure(Guid.CreateVersion7(now), closure);
        db.Closures.Add(added);
        foreach (var call in calls)
        {
            db.Record(call.LosePlanTo(closure, now));
        }

        await change.CommitAsync(cancellationToken);
        return new AddClosureResponse(ClosureResponse.Of(added), [.. calls.Select(CallResponse.From)]);
    }
}

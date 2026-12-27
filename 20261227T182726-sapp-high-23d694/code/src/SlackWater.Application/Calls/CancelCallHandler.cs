using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Outbox;

namespace SlackWater.Application.Calls;

internal sealed class CancelCallHandler(IHarbourDb db, TimeProvider time) : IHandler<CancelCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand request, CancellationToken cancellationToken)
    {
        await using var change = await db.BeginChangeAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == request.CallId, cancellationToken);
        if (call is null)
        {
            return new Failure.NotFound();
        }

        if (!call.AcceptsChange(request.ExpectedRevision))
        {
            return new Failure.Conflict();
        }

        db.Record(call.Cancel(time.GetUtcNow()));
        await change.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

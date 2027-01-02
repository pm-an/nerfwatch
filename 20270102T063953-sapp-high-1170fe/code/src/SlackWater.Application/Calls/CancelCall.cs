using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

internal sealed class CancelCallHandler(IHarbourStore store, TimeProvider time) : IHandler<CancelCallCommand, CallResponse>
{
    public async Task<Outcome<CallResponse>> HandleAsync(CancelCallCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await store.BeginExclusiveAsync(cancellationToken);
        var call = await store.Calls.SingleOrDefaultAsync(call => call.PublicId == request.CallId, cancellationToken);
        if (call is null)
        {
            return new Failure.NotFound();
        }

        if (!call.CanChangeFrom(request.ExpectedRevision))
        {
            return new Failure.Conflict();
        }

        call.Cancel(time.GetUtcNow());
        await store.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

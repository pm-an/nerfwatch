using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

internal sealed class CancelCallHandler(IHarbourDb db, TimeProvider clock) : IHandler<CancelCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginExclusiveAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == request.CallId, cancellationToken);
        if (call is null)
        {
            return new Failure.NotFound(ErrorTexts.UnknownCall);
        }

        if (!call.CanChangeFrom(request.ExpectedRevision))
        {
            return new Failure.Conflict(ErrorTexts.CallChanged);
        }

        call.Cancel(clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CallResponse.For(call);
    }
}

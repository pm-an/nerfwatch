using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;

namespace SlackWater.Application.Calls.CancelCall;

internal sealed class CancelCallHandler(IHarbourDb db, TimeProvider clock) : IHandler<CancelCallCommand, CallResponse>
{
    public Task<Result<CallResponse>> HandleAsync(CancelCallCommand request, CancellationToken cancellationToken) =>
        db.ChangeHarbourAsync(inTransaction => CancelAsync(request, inTransaction), cancellationToken);

    private async Task<Result<CallResponse>> CancelAsync(CancelCallCommand request, CancellationToken cancellationToken)
    {
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == request.CallId, cancellationToken);
        if (call is null)
        {
            return new Failure.NotFound(ErrorTexts.CallNotFound);
        }

        if (!call.CanChangeFrom(request.ExpectedRevision))
        {
            return new Failure.Conflict(ErrorTexts.CallChanged);
        }

        call.Cancel(clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.Of(call);
    }
}

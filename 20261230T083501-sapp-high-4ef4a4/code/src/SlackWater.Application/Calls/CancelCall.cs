using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

internal sealed class CancelCallHandler(IHarbourDb db, TimeProvider clock) : IHandler<CancelCallCommand, CallResponse>
{
    public Task<Result<CallResponse>> HandleAsync(CancelCallCommand request, CancellationToken cancellationToken) =>
        db.ChangePlansAsync(token => CancelAsync(request, token), cancellationToken);

    private async Task<Result<CallResponse>> CancelAsync(CancelCallCommand request, CancellationToken cancellationToken)
    {
        var call = await db.Calls.SingleOrDefaultAsync(candidate => candidate.Id == request.CallId, cancellationToken);
        if (call is null)
        {
            return new Failure.NotFound(ErrorTexts.CallUnknown);
        }

        if (!call.CanChange(request.ExpectedRevision))
        {
            return new Failure.Conflict(ErrorTexts.CallChanged);
        }

        call.Cancel(clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

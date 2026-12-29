using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid Id, int ExpectedRevision);

internal sealed class CancelCallHandler(IHarbourDb db, TimeProvider clock) : IHandler<CancelCallCommand, CallResponse>
{
    public Task<Result<CallResponse>> HandleAsync(CancelCallCommand request, CancellationToken cancellationToken) =>
        db.InTurnAsync(turn => CancelAsync(request, turn), cancellationToken);

    private async Task<Result<CallResponse>> CancelAsync(CancelCallCommand request, CancellationToken cancellationToken)
    {
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == request.Id, cancellationToken);
        if (call is null)
        {
            return new Failure.UnknownCall();
        }

        if (!call.CanChange(request.ExpectedRevision))
        {
            return new Failure.ChangedCall();
        }

        db.Record(call.Cancel(clock.GetUtcNow()));
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.Of(call);
    }
}

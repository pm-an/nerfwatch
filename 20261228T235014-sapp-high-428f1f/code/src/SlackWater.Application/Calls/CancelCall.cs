using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

public sealed class CancelCallHandler(ISlackWaterDb db, TimeProvider clock) : IHandler<CancelCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        await using var change = await db.BeginHarbourChangeAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return new Failure.NotFound(ErrorTexts.UnknownCall);
        }

        if (!call.CanChange(command.ExpectedRevision))
        {
            return new Failure.Conflict(ErrorTexts.StaleCall);
        }

        call.Cancel(clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

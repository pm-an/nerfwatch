using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid Id, int ExpectedRevision);

public sealed class CancelCallHandler(IHarbourDb db, ChangeRecorder recorder)
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginHarbourChangeAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(item => item.PublicId == command.Id, cancellationToken);
        if (call is null)
        {
            return Failure.UnknownCall();
        }

        if (!call.CanChangeFrom(command.ExpectedRevision))
        {
            return Failure.StaleCall();
        }

        call.Cancel();
        recorder.Record(call, CallEventKind.Cancelled, $"{call.VesselName} is cancelled");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

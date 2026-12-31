using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

internal sealed class CancelCallHandler(IHarbourDb db, TimeProvider time) : IHandler<CancelCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand request, CancellationToken cancellationToken)
    {
        await using var change = await db.BeginHarbourChangeAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == request.CallId, cancellationToken);
        if (call is null)
        {
            return new Failure.UnknownCall();
        }

        if (call.RefusalOf(request.ExpectedRevision) is { } refusal)
        {
            return refusal;
        }

        call.Cancel(time.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return CallResponse.Of(call);
    }
}

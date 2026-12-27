using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

public sealed class CancelCallHandler(IHarbourDb db, TimeProvider time)
{
    public Task<Result<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken) =>
        db.ChangeAsync(() => CancelAsync(command, cancellationToken), cancellationToken);

    private async Task<Result<CallResponse>> CancelAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return new Failed<CallResponse>(new NotFound(ErrorTexts.UnknownCall));
        }

        if (RevisionCheck.Conflict(call, command.ExpectedRevision) is { } conflict)
        {
            return new Failed<CallResponse>(conflict);
        }

        db.Record(call.Cancel(time.GetUtcNow()));
        await db.SaveChangesAsync(cancellationToken);
        return new Success<CallResponse>(CallResponse.Of(call));
    }
}

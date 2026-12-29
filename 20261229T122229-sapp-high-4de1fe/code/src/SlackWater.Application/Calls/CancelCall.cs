using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int? ExpectedRevision);

internal sealed class CancelCallValidator : AbstractValidator<CancelCallCommand>
{
    public CancelCallValidator() => RuleFor(command => command.ExpectedRevision).NotNull();
}

public sealed class CancelCallHandler(IValidator<CancelCallCommand> validator, IHarbourStore store, CallJournal journal)
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FailureOfAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        await using var transaction = await store.BeginExclusiveAsync(cancellationToken);
        var call = await store.Calls.SingleOrDefaultAsync(call => call.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound();
        }

        if (call.Revision != command.ExpectedRevision)
        {
            return Failure.Conflict(Messages.StaleRevision);
        }

        if (call.Status == CallStatus.Cancelled)
        {
            return Failure.Conflict(Messages.CancelledCall);
        }

        call.Cancel();
        journal.Record(call, CallEventKind.Cancelled, EventDetails.Cancelled);
        await store.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return CallResponse.From(call);
    }
}

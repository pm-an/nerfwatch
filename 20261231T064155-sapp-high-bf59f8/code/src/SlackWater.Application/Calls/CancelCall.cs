using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Application.Results;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int? ExpectedRevision);

public sealed class CancelCallValidator : AbstractValidator<CancelCallCommand>
{
    public CancelCallValidator() => RuleFor(command => command.ExpectedRevision).NotNull();
}

public sealed class CancelCallHandler(IValidator<CancelCallCommand> validator, IHarbourDb db, CallHistory history)
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FailureAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        await using var change = await db.BeginHarbourChangeAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound();
        }

        if (call.RefusalOfChange(command.ExpectedRevision!.Value) is { } refusal)
        {
            return refusal;
        }

        call.Cancel();
        history.Record(call, CallEventKind.Cancelled, EventTexts.Cancelled);
        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

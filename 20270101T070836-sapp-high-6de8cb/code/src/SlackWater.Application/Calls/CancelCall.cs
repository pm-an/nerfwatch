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

public sealed class CancelCallHandler(IHarbourDb db, IValidator<CancelCallCommand> validator, TimeProvider clock)
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailure();
        }

        await using var transaction = await db.BeginPlanningAsync(cancellationToken);
        var found = await db.CallToChangeAsync(command.CallId, command.ExpectedRevision!.Value, cancellationToken);
        if (found.Value is not { } call)
        {
            return found.Failure!;
        }

        call.Cancel();
        db.RecordCancelled(call, clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

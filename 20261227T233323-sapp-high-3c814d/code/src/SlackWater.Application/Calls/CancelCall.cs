using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int? ExpectedRevision);

public sealed class CancelCallValidator : AbstractValidator<CancelCallCommand>
{
    public CancelCallValidator()
    {
        RuleFor(command => command.ExpectedRevision).NotNull();
    }
}

public sealed class CancelCallHandler(ISlackWaterDb db, CallJournal journal, IValidator<CancelCallCommand> validator)
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        if (validator.Failure(command) is { } invalid)
        {
            return invalid;
        }

        await using var write = await db.BeginWriteAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound();
        }

        if (!call.AcceptsChangeFrom(command.ExpectedRevision))
        {
            return Failure.Conflict();
        }

        journal.Record(call, call.Cancel(), CallJournal.CancelledDetails);
        await db.SaveChangesAsync(cancellationToken);
        await write.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

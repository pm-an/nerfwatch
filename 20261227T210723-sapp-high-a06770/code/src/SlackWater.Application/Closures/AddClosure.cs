using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Data;
using SlackWater.Application.Results;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

public sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    public AddClosureValidator()
    {
        RuleFor(command => command.To).GreaterThan(command => command.From).WithMessage(Messages.PeriodBackwards);
        RuleFor(command => command.Reason).StorableText(200);
    }
}

public sealed class AddClosureHandler(
    IValidator<AddClosureCommand> validator, IHarbourDb db, HarbourReader reader, CallLog log)
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await validator.CheckAsync(command, cancellationToken) is { } failure)
        {
            return failure;
        }

        await using var transaction = await db.BeginExclusiveAsync(cancellationToken);
        var closure = new ClosureEntry
        {
            PublicId = Guid.NewGuid(),
            From = command.From,
            To = command.To,
            Reason = command.Reason,
        };
        db.Closures.Add(closure);
        var affected = await AffectedCallsAsync(command, cancellationToken);
        foreach (var call in affected)
        {
            log.Record(call, call.RequireReplan(), command.Reason);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new AddClosureResponse(ClosureResponse.Of(closure), [.. affected.Select(CallResponse.From)]);
    }

    private async Task<List<ShipCall>> AffectedCallsAsync(AddClosureCommand command, CancellationToken cancellationToken)
    {
        var state = await reader.StateAsync([(command.From, command.To - command.From)], cancellationToken);
        var closure = new Closure(command.From, command.To, command.Reason);
        var ids = HarbourChanges.StaysHitBy(state, closure).Select(stay => stay.CallId).ToList();
        return await db.Calls.Where(call => ids.Contains(call.PublicId))
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
    }
}

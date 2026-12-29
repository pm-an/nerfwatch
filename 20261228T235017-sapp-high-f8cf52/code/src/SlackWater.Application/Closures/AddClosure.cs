using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

public sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    private const int LongestReason = 200;

    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(Messages.StartNotBeforeEnd);
        RuleFor(command => command.Reason).PlainText(LongestReason);
    }
}

public sealed class AddClosureHandler(IHarbourDb db, ChangeRecorder recorder, IValidator<AddClosureCommand> validator)
{
    public async Task<Result<AddClosureResponse>> HandleAsync(
        AddClosureCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FailureAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        await using var transaction = await db.BeginHarbourChangeAsync(cancellationToken);
        var closure = new HarbourClosure
        {
            PublicId = Guid.NewGuid(),
            From = command.From,
            To = command.To,
            Reason = command.Reason,
        };
        db.Closures.Add(closure);
        var affected = await db.Calls
            .Where(ShipCall.InTransitDuring(command.From, command.To))
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        foreach (var call in affected)
        {
            call.RequireReplan();
            recorder.Record(call, CallEventKind.ClosureAffected, $"Harbour closed: {closure.Reason}");
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new AddClosureResponse(ClosureResponse.Of(closure), [.. affected.Select(CallResponse.From)]);
    }
}

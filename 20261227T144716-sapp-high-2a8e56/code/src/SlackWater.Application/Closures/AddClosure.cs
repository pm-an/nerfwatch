using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

public sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(ValidationMessages.StartNotBeforeEnd);
        RuleFor(command => command.Reason).IsText(200);
    }
}

public sealed class AddClosureHandler(
    ISlackWaterDb db, IVisitPlanner planner, CallJournal journal, IValidator<AddClosureCommand> validator)
{
    public async Task<Outcome<AddClosureResponse>> HandleAsync(AddClosureCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FindErrorsAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        await using var transaction = await db.BeginPlanChangeAsync(cancellationToken);
        var closure = new HarbourClosure
        {
            PublicId = Guid.NewGuid(),
            From = command.From,
            To = command.To,
            Reason = command.Reason,
        };
        db.Closures.Add(closure);

        var affected = await FindAffectedCallsAsync(closure.ToClosure(), cancellationToken);
        foreach (var call in affected)
        {
            journal.Record(call, call.LosePlace(), EventDetails.ClosedBy(closure.Reason));
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new AddClosureResponse(
            new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason),
            [.. affected.Select(CallResponse.From)]);
    }

    /// <summary>The calls whose own transit meets the closure. A ship that lies at its berth meanwhile is not affected.</summary>
    private async Task<List<ShipCall>> FindAffectedCallsAsync(Closure closure, CancellationToken cancellationToken)
    {
        var present = await db.PlannedCallsDuring(closure.From, closure.To)
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        var closed = new HarbourState(
            await db.Berths.AsNoTracking().ToListAsync(cancellationToken),
            [],
            await db.Rules.AsNoTracking().ToListAsync(cancellationToken),
            [closure],
            []);
        return
        [
            .. present.Where(call => planner
                .Check(closed, call.ToVisit(), call.PlannedBerth!, call.PlannedArrival!.Value)
                .Contains(ViolationCodes.HarbourClosed)),
        ];
    }
}

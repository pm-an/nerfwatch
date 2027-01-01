using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset? From, DateTimeOffset? To, string? Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

internal sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    public AddClosureValidator()
    {
        RuleFor(command => command.From).SupportedTime();
        RuleFor(command => command.To).SupportedTime();
        RuleFor(command => command.From)
            .Must((command, from) => from < command.To)
            .When(command => command is { From: not null, To: not null })
            .WithMessage(ErrorTexts.StartBeforeEnd);
        RuleFor(command => command.Reason).StorableText(200);
    }
}

public sealed class AddClosureHandler(
    IHarbourDb db, IVisitPlanner planner, IValidator<AddClosureCommand> validator, TimeProvider clock)
{
    public async Task<Result<AddClosureResponse>> HandleAsync(
        AddClosureCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailure();
        }

        var closure = new ClosureEntry
        {
            PublicId = Guid.NewGuid(),
            From = command.From!.Value.ToStored(),
            To = command.To!.Value.ToStored(),
            Reason = command.Reason!,
        };
        await using var transaction = await db.BeginPlanningAsync(cancellationToken);
        var affected = await AffectedCallsAsync(closure, cancellationToken);
        db.Closures.Add(closure);
        var now = clock.GetUtcNow();
        foreach (var call in affected)
        {
            call.RequireReplan();
            db.RecordClosureAffected(call, closure.Reason, now);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new AddClosureResponse(ClosureResponse.Of(closure), [.. affected.Select(CallResponse.From)]);
    }

    private async Task<List<ShipCall>> AffectedCallsAsync(ClosureEntry closure, CancellationToken cancellationToken)
    {
        var rules = await db.RulesAsync(cancellationToken);
        var berths = await db.BerthsAsync(cancellationToken);
        var nearby = await db.PlannedIn(new Interval(closure.From, closure.To), rules.LongestTransit())
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);

        // A harbour with nothing but this closure: the rules then say whether it stops the call.
        var onlyClosure = new HarbourState(
            berths, [], rules, [new Closure(closure.From, closure.To, closure.Reason)], []);
        return
        [
            .. nearby.Where(call => planner
                .Check(onlyClosure, call.ToVisit(), call.PlannedBerth!, call.PlannedArrival!.Value)
                .Contains(ViolationCodes.HarbourClosed)),
        ];
    }
}

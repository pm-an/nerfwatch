using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

public sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(ErrorTexts.PeriodOrder);
        RuleFor(command => command.Reason).Text(200);
    }
}

public sealed class AddClosureHandler(ISlackWaterDb db, TimeProvider clock, IValidator<AddClosureCommand> validator)
    : ValidatingHandler<AddClosureCommand, AddClosureResponse>(validator)
{
    protected override async Task<Result<AddClosureResponse>> ExecuteAsync(AddClosureCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginHarbourTransactionAsync(cancellationToken);
        var closure = new HarbourClosure(command.From, command.To, command.Reason);
        db.Closures.Add(closure);

        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var nearby = await db.Calls
            .PlannedBetween(closure.From, closure.To)
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var affected = nearby
            .Where(call => call.ApplyClosure(closure.ToClosure(), HarbourCalendar.RulesAt(rules, call.PlannedArrival!.Value).Transit, now))
            .Select(CallResponse.From)
            .ToList();

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new AddClosureResponse(ClosureResponse.Of(closure), affected);
    }
}

using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Harbours;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

public sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    public const int MaximumReasonLength = 200;

    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(ErrorTexts.StartNotBeforeEnd);
        RuleFor(command => command.Reason).IsText(MaximumReasonLength);
    }
}

public sealed class AddClosureHandler(
    IHarbourDbContext db,
    HarbourReader reader,
    IValidator<AddClosureCommand> validator,
    TimeProvider clock)
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand command, CancellationToken cancellationToken)
    {
        if (validator.FindProblems(command) is { } problems)
        {
            return problems;
        }

        await using var transaction = await db.BeginPlanChangeAsync(cancellationToken);
        var closure = new Closure(command.From, command.To, command.Reason);
        var recorded = new RecordedClosure(closure);
        db.Closures.Add(recorded);

        var affected = await FindAffectedCallsAsync(new Period(closure.From, closure.To), cancellationToken);
        foreach (var call in affected)
        {
            call.LosePlanTo(closure, clock.GetUtcNow());
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new AddClosureResponse(
            new ClosureResponse(recorded.PublicId, recorded.From, recorded.To, recorded.Reason),
            [.. affected.Select(CallResponse.From)]);
    }

    private async Task<List<ShipCall>> FindAffectedCallsAsync(Period closed, CancellationToken cancellationToken)
    {
        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var candidates = await reader.PlannedCallsPassing(closed, rules).ToListAsync(cancellationToken);
        return candidates.FindAll(call => call.PlannedTimes(rules)?.TransitOverlaps(closed) == true);
    }
}

using System.Linq.Expressions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Application.Persistence;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason)
{
    internal static readonly Expression<Func<ClosureEntity, ClosureResponse>> Projection =
        closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason);

    internal static readonly Func<ClosureEntity, ClosureResponse> Of = Projection.Compile();
}

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

public sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    private const int LongestReason = 200;

    public AddClosureValidator()
    {
        RuleFor(command => command.To).GreaterThan(command => command.From);
        RuleFor(command => command.Reason).BoundedText(LongestReason);
    }
}

public sealed class AddClosureHandler(
    IHarbourDbContext db,
    IValidator<AddClosureCommand> validator,
    IVisitPlanner planner,
    CallRecorder recorder)
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Failures.Invalid(validation);
        }

        await using var transaction = await db.BeginPlanChangeAsync(cancellationToken);
        var closure = new ClosureEntity
        {
            PublicId = Guid.NewGuid(),
            From = command.From.ToUniversalTime(),
            To = command.To.ToUniversalTime(),
            Reason = command.Reason,
        };
        db.Closures.Add(closure);
        var affected = await AffectedAsync(closure, cancellationToken);
        affected.ForEach(call => recorder.RequireNewPlan(call, closure));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success(new AddClosureResponse(ClosureResponse.Of(closure), [.. affected.Select(CallResponse.From)]));
    }

    private async Task<List<ShipCall>> AffectedAsync(ClosureEntity closure, CancellationToken cancellationToken)
    {
        var rules = await db.Rules.AsNoTracking().ToRules().ToListAsync(cancellationToken);
        var berths = await db.Berths.AsNoTracking().ToBerths().ToListAsync(cancellationToken);
        var near = await db.Calls
            .PlannedDuring(db.Rules, rules[0].ValidFrom, closure.From, closure.To)
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);

        // Only the transits count, not the stay between them; the domain decides which do.
        var harbour = new HarbourState(berths, [], rules, [new Closure(closure.From, closure.To, closure.Reason)], []);
        return
        [
            .. near.Where(call => planner
                .Check(harbour, call.ToVisit(), call.PlannedBerth!, call.PlannedArrival!.Value)
                .Contains(ViolationCodes.HarbourClosed)),
        ];
    }
}

using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid Id, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

internal sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator(ISlackWaterDb db) =>
        RuleFor(command => new[] { command.Berth }.AsEnumerable()).KnownBerths(db).OverridePropertyName(nameof(PlanCallCommand.Berth));
}

public sealed class PlanCallHandler(
    ISlackWaterDb db,
    HarbourReader harbour,
    IVisitPlanner planner,
    IValidator<PlanCallCommand> validator,
    TimeProvider clock)
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Failure.Invalid(validation);
        }

        await using var change = await db.BeginPlanChangeAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == command.Id, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound();
        }

        if (!call.CanChange(command.ExpectedRevision))
        {
            return Failure.Conflict();
        }

        var state = await harbour.ReadAsync(command.Arrival, command.Arrival, call.Stay, [call.PublicId], cancellationToken);
        var violations = planner.Check(state, call.ToVisit(), command.Berth, command.Arrival);
        if (violations.Count > 0)
        {
            return Failure.BrokenRules(violations);
        }

        db.Record(call, call.Plan(command.Berth, command.Arrival), clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

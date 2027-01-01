using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string? Berth, DateTimeOffset? Arrival, int? ExpectedRevision);

internal sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator()
    {
        RuleFor(command => command.Berth).NotNull();
        RuleFor(command => command.Arrival).SupportedTime();
        RuleFor(command => command.ExpectedRevision).NotNull();
    }
}

public sealed class PlanCallHandler(
    IHarbourDb db, IVisitPlanner planner, IValidator<PlanCallCommand> validator, TimeProvider clock)
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailure();
        }

        await using var transaction = await db.BeginPlanningAsync(cancellationToken);
        if (!(await db.BerthCodesAsync(cancellationToken)).Contains(command.Berth!))
        {
            return InvalidInput.For(nameof(command.Berth), ErrorTexts.UnknownBerth);
        }

        var found = await db.CallToChangeAsync(command.CallId, command.ExpectedRevision!.Value, cancellationToken);
        if (found.Value is not { } call)
        {
            return found.Failure!;
        }

        var arrival = command.Arrival!.Value.ToStored();
        var state = await db.StateAsync(new Interval(arrival, arrival + call.Stay), cancellationToken);
        var violations = planner.Check(state, call.ToVisit(), command.Berth!, arrival);
        if (violations.Count > 0)
        {
            return new RulesBroken(violations);
        }

        db.RecordPlanned(call, call.Plan(command.Berth!, arrival), clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

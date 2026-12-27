using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Application.Persistence;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator(IHarbourDbContext db) => RuleFor(command => command.Berth).KnownBerth(db);
}

public sealed class PlanCallHandler(
    IHarbourDbContext db,
    IValidator<PlanCallCommand> validator,
    HarbourLoader harbour,
    IVisitPlanner planner,
    CallRecorder recorder)
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Failures.Invalid(validation);
        }

        await using var transaction = await db.BeginPlanChangeAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(c => c.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return Failures.CallNotFound;
        }

        if (!call.AcceptsChange(command.ExpectedRevision))
        {
            return Failures.CallChanged;
        }

        var arrival = command.Arrival.ToUniversalTime();
        var state = await harbour.LoadAsync(arrival, Instants.Add(arrival, call.Stay), [], cancellationToken);
        var broken = planner.Check(state, call.ToVisit(), command.Berth, arrival);
        if (broken.Count > 0)
        {
            return Failures.Rules(broken);
        }

        recorder.Plan(call, command.Berth, arrival);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success(CallResponse.From(call));
    }
}

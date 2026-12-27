using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid Id, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator(IHarbourDbContext db)
    {
        // Compared here rather than in the query, which could not take every text a client may send.
        RuleFor(command => command.Berth)
            .MustAsync(async (code, cancellationToken) => (await db.BerthCodesAsync(cancellationToken)).Contains(code))
            .WithMessage(ErrorTexts.UnknownBerth);
    }
}

public sealed class PlanCallHandler(
    IValidator<PlanCallCommand> validator,
    IHarbourDbContext db,
    HarbourReader harbour,
    IVisitPlanner planner,
    CallJournal journal)
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        return validation.IsValid
            ? await db.WithPlanLockAsync(() => PlanAsync(command, cancellationToken), cancellationToken)
            : validation.ToFailure();
    }

    private async Task<Result<CallResponse>> PlanAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        var call = await db.Calls.SingleOrDefaultAsync(candidate => candidate.PublicId == command.Id, cancellationToken);
        if (CallRules.RefuseChange(call, command.ExpectedRevision) is { } refusal)
        {
            return refusal;
        }

        var visit = call!.ToVisit();
        var state = await harbour.ForStaysAsync(command.Arrival, command.Arrival.Shift(visit.Stay), cancellationToken);
        var violations = planner.Check(state, visit, command.Berth, command.Arrival);
        if (violations.Count > 0)
        {
            return new Failure.Rejected(violations);
        }

        journal.Record(call, call.Plan(command.Berth, command.Arrival));
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

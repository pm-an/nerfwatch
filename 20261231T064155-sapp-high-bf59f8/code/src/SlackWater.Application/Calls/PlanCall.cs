using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Application.Results;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string? Berth, DateTimeOffset? Arrival, int? ExpectedRevision);

public sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator(IHarbourDb db)
    {
        RuleFor(command => command.Berth)
            .NotNull()
            .MustAsync(async (berth, cancellationToken) =>
                berth is null || (await db.BerthCodesAsync(cancellationToken)).Contains(berth))
            .WithMessage(ErrorTexts.UnknownBerth);
        RuleFor(command => command.Arrival).NotNull();
        RuleFor(command => command.ExpectedRevision).NotNull();
    }
}

public sealed class PlanCallHandler(
    IValidator<PlanCallCommand> validator, IHarbourDb db, HarbourReader harbour, IVisitPlanner planner, CallHistory history)
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FailureAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        await using var change = await db.BeginHarbourChangeAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound();
        }

        if (call.RefusalOfChange(command.ExpectedRevision!.Value) is { } refusal)
        {
            return refusal;
        }

        var (berth, arrival) = (command.Berth!, command.Arrival!.Value);
        var state = await harbour.ReadAsync(arrival, HarbourTimes.Shift(arrival, call.Stay), cancellationToken);
        var violations = planner.Check(state, call.ToVisit(), berth, arrival);
        if (violations.Count > 0)
        {
            return Failure.Broken(violations);
        }

        history.RecordPlanned(call, berth, arrival);
        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

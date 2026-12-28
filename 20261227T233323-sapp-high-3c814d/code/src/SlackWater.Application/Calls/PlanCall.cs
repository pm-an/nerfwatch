using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string? Berth, DateTimeOffset? Arrival, int? ExpectedRevision);

public sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator()
    {
        RuleFor(command => command.Berth).NotEmpty();
        RuleFor(command => command.Arrival).NotNull();
        RuleFor(command => command.ExpectedRevision).NotNull();
    }
}

public sealed class PlanCallHandler(
    ISlackWaterDb db, HarbourReader reader, CallJournal journal, IVisitPlanner planner, IValidator<PlanCallCommand> validator)
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        if (validator.Failure(command) is { } invalid)
        {
            return invalid;
        }

        await using var write = await db.BeginWriteAsync(cancellationToken);
        if (!await db.Berths.AnyAsync(berth => berth.Code == command.Berth && !command.Berth!.Contains('\0'), cancellationToken))
        {
            return Failure.Invalid(nameof(command.Berth), ErrorTexts.UnknownBerth);
        }

        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound();
        }

        if (!call.AcceptsChangeFrom(command.ExpectedRevision))
        {
            return Failure.Conflict();
        }

        var arrival = command.Arrival!.Value;
        var visit = call.ToVisit();
        var state = await reader.StateAsync(arrival, arrival.Shift(visit.Stay), cancellationToken);
        var violations = planner.Check(state, visit, command.Berth!, arrival);
        if (violations.Count > 0)
        {
            return Failure.BrokenRules(violations);
        }

        var kind = call.PlanAt(command.Berth!, arrival);
        journal.Record(call, kind, CallJournal.Planned(command.Berth!, arrival));
        await db.SaveChangesAsync(cancellationToken);
        await write.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

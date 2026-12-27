using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed class PlanCallHandler(
    ISlackWaterDb db,
    HarbourReader harbour,
    IVisitPlanner planner,
    CallJournal journal)
{
    public Task<Result<CallResponse>> HandleAsync(PlanCallCommand command, CancellationToken cancellationToken) =>
        db.RunExclusivelyAsync(() => PlanAsync(command, cancellationToken), cancellationToken);

    private async Task<Result<CallResponse>> PlanAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        // The berth code is compared here, not in the database, which cannot take every string.
        var berths = await db.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);
        if (!berths.Contains(command.Berth))
        {
            return Failures.Invalid(nameof(command.Berth), ErrorTexts.UnknownBerth);
        }

        var call = await db.Calls.SingleOrDefaultAsync(found => found.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return Failures.NotFound();
        }

        if (!call.CanChangeFrom(command.ExpectedRevision))
        {
            return Failures.Conflict();
        }

        var visit = call.ToVisit();
        var state = await harbour.ReadAsync(command.Arrival, command.Arrival.Shift(visit.Stay), cancellationToken);
        var violations = planner.Check(state, visit, command.Berth, command.Arrival);
        if (violations.Count > 0)
        {
            return Failures.RuleBroken(violations);
        }

        journal.Record(call, call.Plan(command.Berth, command.Arrival));
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

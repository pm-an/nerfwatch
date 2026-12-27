using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

/// <summary>A place the planner wants for a call, based on the revision they saw.</summary>
public sealed record WantedStay(Guid CallId, Slot Slot, int ExpectedRevision);

/// <summary>Saves the wanted stays together, or none of them.</summary>
public sealed class StaySaver(ISlackWaterDb db, IVisitPlanner planner, CallJournal journal)
{
    public async Task<Outcome<IReadOnlyList<CallResponse>>> SaveAsync(
        IReadOnlyList<WantedStay> wanted, CancellationToken cancellationToken)
    {
        if (await FindUnknownBerthsAsync(wanted, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        await using var transaction = await db.BeginPlanChangeAsync(cancellationToken);
        var ids = wanted.Select(stay => stay.CallId).ToArray();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < wanted.Count)
        {
            return new Failure.UnknownCall();
        }

        if (!wanted.All(stay => calls[stay.CallId].CanChangeFrom(stay.ExpectedRevision)))
        {
            return new Failure.Conflict();
        }

        var violations = await FindViolationsAsync(wanted, calls, cancellationToken);
        if (violations.Count > 0)
        {
            return new Failure.RulesBroken(violations);
        }

        foreach (var stay in wanted)
        {
            var call = calls[stay.CallId];
            journal.Record(call, call.Plan(stay.Slot), EventDetails.Planned(stay.Slot));
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return wanted.Select(stay => CallResponse.From(calls[stay.CallId])).ToArray();
    }

    private async Task<Failure.Invalid?> FindUnknownBerthsAsync(IReadOnlyList<WantedStay> wanted, CancellationToken cancellationToken)
    {
        var known = await db.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);
        ValidationFailure[] errors =
        [
            .. wanted.Select(stay => stay.Slot.BerthCode)
                .Except(known)
                .Select(code => new ValidationFailure(nameof(DayPlans.DayPlanStay.Berth), ValidationMessages.UnknownBerth, code)),
        ];
        return errors.Length == 0 ? null : new Failure.Invalid(errors);
    }

    private async Task<IReadOnlyList<string>> FindViolationsAsync(
        IReadOnlyList<WantedStay> wanted, Dictionary<Guid, ShipCall> calls, CancellationToken cancellationToken)
    {
        PlannedStay[] stays =
            [.. wanted.Select(stay => new PlannedStay(stay.CallId, stay.Slot.BerthCode, stay.Slot.Arrival, calls[stay.CallId].Stay))];
        var harbour = await db.LoadHarbourAsync(
            stays.Min(stay => stay.Arrival), stays.Max(stay => stay.Arrival.Shift(stay.Stay)), cancellationToken);
        var planned = harbour with
        {
            PlannedStays = [.. harbour.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)), .. stays],
        };
        return
        [
            .. stays
                .SelectMany(stay => planner.Check(planned, calls[stay.CallId].ToVisit(), stay.BerthCode, stay.Arrival))
                .Distinct(),
        ];
    }
}

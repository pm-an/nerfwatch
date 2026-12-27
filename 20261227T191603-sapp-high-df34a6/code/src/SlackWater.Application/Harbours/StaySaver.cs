using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Harbours;

/// <summary>Plans one or more calls together: all of them, or none when one cannot be planned.</summary>
public sealed class StaySaver(IHarbourDbContext db, HarbourReader reader, IVisitPlanner planner, TimeProvider clock)
{
    public async Task<Result<IReadOnlyList<ShipCall>>> SaveAsync(
        IReadOnlyList<DayPlanStay> stays,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginPlanChangeAsync(cancellationToken);
        var codes = await db.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);
        if (stays.FirstOrDefault(stay => !codes.Contains(stay.Berth)) is not null)
        {
            return new InvalidInput(new Dictionary<string, string[]> { [nameof(DayPlanStay.Berth)] = [ErrorTexts.UnknownBerth] });
        }

        var ids = stays.Select(stay => stay.CallId).ToArray();
        var found = await db.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (found.Count < stays.Count)
        {
            return new NotFound(ErrorTexts.UnknownCall);
        }

        if (stays.Any(stay => !found[stay.CallId].CanChangeFrom(stay.ExpectedRevision)))
        {
            return new Conflict(ErrorTexts.StaleCall);
        }

        var violations = await FindViolationsAsync(stays, found, cancellationToken);
        if (violations.Count > 0)
        {
            return new RulesBroken(violations);
        }

        foreach (var stay in stays)
        {
            found[stay.CallId].Plan(new Slot(stay.Berth, stay.Arrival), clock.GetUtcNow());
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return stays.Select(stay => found[stay.CallId]).ToList();
    }

    private async Task<List<string>> FindViolationsAsync(
        IReadOnlyList<DayPlanStay> stays,
        Dictionary<Guid, ShipCall> calls,
        CancellationToken cancellationToken)
    {
        var added = stays
            .Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].Visit.Stay))
            .ToList();
        var period = new Period(added.Min(stay => stay.Arrival), added.Max(stay => stay.Arrival.Shift(stay.Stay)));
        var current = await reader.ReadStateAsync(period, cancellationToken);
        var state = current with
        {
            PlannedStays = [.. current.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)), .. added],
        };

        return added
            .SelectMany(stay => planner.Check(state, calls[stay.CallId].Visit, stay.BerthCode, stay.Arrival))
            .Distinct()
            .ToList();
    }
}

using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Harbours;

/// <summary>Reads the part of the harbour that matters to a period.</summary>
public sealed class HarbourReader(IHarbourDbContext db)
{
    /// <summary>Everything that can decide whether stays that begin and end in the period are valid.</summary>
    public async Task<HarbourState> ReadStateAsync(Period stays, CancellationToken cancellationToken)
    {
        var berths = await db.Berths.AsNoTracking().ToListAsync(cancellationToken);
        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var transit = rules.Max(version => version.Transit);
        var visits = new Period(stays.From.Shift(-transit), stays.To.Shift(transit));
        var tides = await TidesAround(visits).ToListAsync(cancellationToken);
        var closures = await ClosuresIn(visits)
            .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);

        var apart = transit + rules.Max(version => version.Turnaround);
        var planned = await PlannedCallsAtBerth(new Period(visits.From.Shift(-apart), visits.To.Shift(apart)))
            .AsNoTracking()
            .Select(call => new PlannedStay(
                call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes)))
            .ToListAsync(cancellationToken);

        return new HarbourState(berths, tides, rules, closures, planned);
    }

    /// <summary>Tide points in the period and the nearest one on each side.</summary>
    public IQueryable<TidePoint> TidesAround(Period period) =>
        db.Tides.AsNoTracking()
            .Where(point => !db.Tides.Any(other => other.At > point.At && other.At < period.From))
            .Where(point => !db.Tides.Any(other => other.At < point.At && other.At >= period.To))
            .OrderBy(point => point.At);

    public IQueryable<RecordedClosure> ClosuresIn(Period period) =>
        db.Closures.AsNoTracking()
            .Where(closure => closure.From < period.To && closure.To > period.From)
            .OrderBy(closure => closure.From);

    /// <summary>Calls that wait or need a new plan.</summary>
    public IQueryable<ShipCall> OpenCalls() =>
        db.Calls
            .Where(call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan)
            .OrderBy(call => call.RequestedArrival)
            .ThenBy(call => call.Id);

    /// <summary>
    /// Planned calls that may be in the harbour or its channel during the period. The longest transit of all versions
    /// is taken, so the exact times still have to be checked.
    /// </summary>
    public IQueryable<ShipCall> PlannedCallsPassing(Period period, IEnumerable<HarbourRules> rules)
    {
        var transit = rules.Max(version => version.Transit);
        return PlannedCallsAtBerth(new Period(period.From.Shift(-transit), period.To.Shift(transit)));
    }

    private IQueryable<ShipCall> PlannedCallsAtBerth(Period period) =>
        db.Calls
            .Where(call => call.Status == CallStatus.Planned)
            .Where(call => call.PlannedArrival < period.To
                && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) > period.From)
            .OrderBy(call => call.PlannedArrival)
            .ThenBy(call => call.Id);
}

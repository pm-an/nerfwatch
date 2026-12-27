using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Common;

/// <summary>Reads the part of the harbour that matters for a period.</summary>
public sealed class HarbourReader(IHarbourDbContext db)
{
    /// <summary>How far ahead a suggestion or a day plan looks from the requested arrival.</summary>
    private static readonly TimeSpan Horizon = TimeSpan.FromHours(48);

    /// <summary>What is needed to check or suggest these visits.</summary>
    public Task<HarbourState> ForRequestsAsync(IReadOnlyCollection<Visit> visits, CancellationToken cancellationToken) =>
        ForStaysAsync(
            visits.Min(visit => visit.RequestedArrival),
            visits.Max(visit => visit.RequestedArrival.Shift(Horizon + visit.Stay)),
            cancellationToken);

    /// <summary>What is needed to check stays that lie between the two moments.</summary>
    public async Task<HarbourState> ForStaysAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var berths = await db.Berths.AsNoTracking().ToListAsync(cancellationToken);
        var rules = await RulesAsync(cancellationToken);

        // Far enough for the transits of both ships and the turnaround between them.
        var margin = (2 * rules.Max(version => version.Transit)) + rules.Max(version => version.Turnaround);
        var (start, end) = (from.Shift(-margin), to.Shift(margin));
        var tides = await TidesAsync(start, end, cancellationToken);
        var closures = await db.Closures.AsNoTracking()
            .Where(closure => closure.From < end && closure.To > start)
            .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        var planned = await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Planned && call.PlannedArrival < end && call.PlannedDeparture > start)
            .Select(call => new PlannedStay(
                call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes)))
            .ToListAsync(cancellationToken);
        return new HarbourState(berths, tides, rules, closures, planned);
    }

    public async Task<IReadOnlyList<HarbourRules>> RulesAsync(CancellationToken cancellationToken) =>
        await db.Rules.AsNoTracking().OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);

    /// <summary>The tide points in the period and the nearest one on each side, in order of time.</summary>
    public async Task<IReadOnlyList<TidePoint>> TidesAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var points = db.TidePoints.AsNoTracking();
        var before = await points.Where(point => point.At < from)
            .OrderByDescending(point => point.At).Take(1).ToListAsync(cancellationToken);
        var within = await points.Where(point => point.At >= from && point.At <= to)
            .OrderBy(point => point.At).ToListAsync(cancellationToken);
        var after = await points.Where(point => point.At > to)
            .OrderBy(point => point.At).Take(1).ToListAsync(cancellationToken);
        return [.. before, .. within, .. after];
    }
}

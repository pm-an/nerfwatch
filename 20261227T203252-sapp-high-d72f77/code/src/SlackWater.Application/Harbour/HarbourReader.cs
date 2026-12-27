using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

/// <summary>Reads the part of the harbour that the domain rules need.</summary>
public sealed class HarbourReader(ISlackWaterDb db)
{
    /// <summary>Everything that matters to visits that arrive between the two moments.</summary>
    public async Task<HarbourState> ReadAsync(
        DateTimeOffset firstArrival,
        DateTimeOffset lastArrival,
        TimeSpan longestStay,
        IReadOnlyCollection<Guid> replanned,
        CancellationToken cancellationToken)
    {
        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var timetable = new Timetable(rules);
        var margin = timetable.LongestTransit + timetable.LongestTurnaround;
        var from = firstArrival.Shift(-margin);
        var to = lastArrival.Shift(longestStay + margin);
        var berths = await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);
        var tides = await TidesAroundAsync(from, to, cancellationToken);
        var closures = await db.Closures.AsNoTracking()
            .Where(closure => closure.From < to && closure.To > from)
            .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        var stays = await ReadStaysAsync(from.Shift(-margin), to.Shift(margin), replanned, cancellationToken);
        return new HarbourState(berths, tides, rules, closures, stays);
    }

    /// <summary>The tide points of a period and the nearest one on each side of it.</summary>
    public Task<List<TidePoint>> TidesAroundAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) => db.Tides
        .AsNoTracking()
        .Where(point =>
            point.At >= (db.Tides.Where(before => before.At < from).Max(before => (DateTimeOffset?)before.At) ?? from)
            && point.At <= (db.Tides.Where(after => after.At >= to).Min(after => (DateTimeOffset?)after.At) ?? to))
        .OrderBy(point => point.At)
        .ToListAsync(cancellationToken);

    private Task<List<PlannedStay>> ReadStaysAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        IReadOnlyCollection<Guid> replanned,
        CancellationToken cancellationToken) => db.Calls
        .AsNoTracking()
        .Where(call => call.Status == CallStatus.Planned
            && call.PlannedArrival < to
            && call.PlannedDeparture > from
            && !replanned.Contains(call.PublicId))
        .Select(call => new PlannedStay(call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes)))
        .ToListAsync(cancellationToken);
}

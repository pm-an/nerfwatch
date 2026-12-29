using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

/// <summary>Reads the part of the harbour that the rules need.</summary>
public sealed class HarbourReader(IHarbourDb db)
{
    public async Task<IReadOnlyList<Berth>> BerthsAsync(CancellationToken cancellationToken) =>
        await db.Berths.AsNoTracking().OrderBy(berth => berth.Code).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<HarbourRules>> RulesAsync(CancellationToken cancellationToken) =>
        await db.Rules.AsNoTracking().OrderBy(rules => rules.ValidFrom).ToListAsync(cancellationToken);

    /// <summary>The tide points in the period and the nearest one on each side.</summary>
    public async Task<IReadOnlyList<TidePoint>> TidesAsync(
        DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var tides = db.Tides.AsNoTracking();
        var before = await tides.Where(tide => tide.At < from).OrderByDescending(tide => tide.At).Take(1)
            .ToListAsync(cancellationToken);
        var within = await tides.Where(tide => tide.At >= from && tide.At <= to).OrderBy(tide => tide.At)
            .ToListAsync(cancellationToken);
        var after = await tides.Where(tide => tide.At > to).OrderBy(tide => tide.At).Take(1)
            .ToListAsync(cancellationToken);
        return [.. before, .. within, .. after];
    }

    /// <summary>The harbour as far as it matters to visits that arrive between the two times.</summary>
    public async Task<HarbourState> StateAsync(
        DateTimeOffset firstArrival,
        DateTimeOffset lastArrival,
        TimeSpan longestStay,
        CancellationToken cancellationToken)
    {
        var rules = await RulesAsync(cancellationToken);
        var transit = rules.Max(version => version.Transit);
        var turnaround = rules.Max(version => version.Turnaround);
        var from = firstArrival.Shift(-transit);
        var to = lastArrival.Shift(longestStay + transit);
        var closures = await db.Closures.AsNoTracking()
            .Where(closure => closure.From < to && closure.To > from)
            .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);
        return new HarbourState(
            await BerthsAsync(cancellationToken),
            await TidesAsync(from, to, cancellationToken),
            rules,
            closures,
            await StaysAsync(from.Shift(-turnaround), to.Shift(turnaround), cancellationToken));
    }

    private async Task<IReadOnlyList<PlannedStay>> StaysAsync(
        DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        await db.Calls.AsNoTracking()
            .Where(call => call.Status == CallStatus.Planned && call.ChannelFrom < to && call.ChannelUntil > from)
            .Select(call => new PlannedStay(
                call.PublicId,
                call.PlannedBerth!,
                call.PlannedArrival!.Value,
                TimeSpan.FromMinutes(call.StayMinutes)))
            .ToListAsync(cancellationToken);
}

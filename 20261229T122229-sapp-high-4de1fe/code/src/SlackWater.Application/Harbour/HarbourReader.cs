using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

public sealed class HarbourReader(IHarbourStore store)
{
    public async Task<IReadOnlyList<Berth>> BerthsAsync(CancellationToken cancellationToken) =>
        await store.Berths.AsNoTracking()
            .OrderBy(berth => berth.Code)
            .Select(berth => new Berth(berth.Code, berth.Length, berth.Depth, berth.HasShorePower))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<HarbourRules>> RulesAsync(CancellationToken cancellationToken)
    {
        var versions = await store.Rules.AsNoTracking().OrderBy(rules => rules.ValidFrom).ToListAsync(cancellationToken);
        return
        [
            .. versions.Select(rules => new HarbourRules(
                rules.ValidFrom,
                rules.ChannelDepth,
                rules.UnderKeelClearance,
                rules.BerthClearance,
                TimeSpan.FromMinutes(rules.TurnaroundMinutes),
                TimeSpan.FromMinutes(rules.TransitMinutes))),
        ];
    }

    /// <summary>The tide points in the period and the nearest one on each side of it.</summary>
    public async Task<IReadOnlyList<TidePoint>> TidesAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        await store.Tides.AsNoTracking()
            .Where(tide =>
                tide.At >= (store.Tides.Where(other => other.At < from).Max(other => (DateTimeOffset?)other.At) ?? from)
                && tide.At <= (store.Tides.Where(other => other.At > to).Min(other => (DateTimeOffset?)other.At) ?? to))
            .OrderBy(tide => tide.At)
            .Select(tide => new TidePoint(tide.At, tide.Height))
            .ToListAsync(cancellationToken);

    public IQueryable<ClosureEntity> Closures(DateTimeOffset from, DateTimeOffset to) =>
        store.Closures.AsNoTracking()
            .Where(closure => closure.From < to && closure.To > from)
            .OrderBy(closure => closure.From);

    /// <summary>Everything the rules need to judge visits whose stays lie between the two times.</summary>
    public async Task<HarbourState> StateAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var rules = await RulesAsync(cancellationToken);
        var margin = rules.Max(version => version.Transit) + rules.Max(version => version.Turnaround);
        var (first, last) = (from.Shift(-margin), to.Shift(margin));

        var stays = await store.Calls.AsNoTracking()
            .Where(HarbourQueries.PlannedBetween(first.Shift(-margin), last.Shift(margin)))
            .Select(call => new PlannedStay(
                call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes)))
            .ToListAsync(cancellationToken);
        var closures = await Closures(first, last)
            .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
            .ToListAsync(cancellationToken);

        return new HarbourState(
            await BerthsAsync(cancellationToken), await TidesAsync(first, last, cancellationToken), rules, closures, stays);
    }
}

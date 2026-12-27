using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Domain;

namespace SlackWater.Application.Harbours;

/// <summary>Reads the part of the harbour that can matter for ships in a period.</summary>
internal sealed class HarbourReader(IHarbourDb db)
{
    /// <summary>Everything that can matter for the arrivals a suggestion or a day plan may choose for these visits.</summary>
    public Task<HarbourState> ReadForSlotsAsync(IReadOnlyCollection<Visit> visits, CancellationToken cancellationToken) =>
        ReadAsync(
            visits.Min(visit => visit.RequestedArrival),
            visits.Max(visit => visit.RequestedArrival.AddUpToLimit(SlotGrid.LongestWait + visit.Stay)),
            cancellationToken);

    /// <summary>Everything that can matter for ships that are at a berth between two moments.</summary>
    public async Task<HarbourState> ReadAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var rules = await db.Rules.OrderBy(version => version.ValidFrom).ToListAsync(cancellationToken);
        var reach = (2 * rules.Max(version => version.Transit)) + rules.Max(version => version.Turnaround);
        var start = from.AddUpToLimit(-reach);
        var end = to.AddUpToLimit(reach);
        return new HarbourState(
            await db.Berths.ToListAsync(cancellationToken),
            await db.Tides.Around(start, end).ToListAsync(cancellationToken),
            rules,
            await db.Closures.AsNoTracking().Overlapping(start, end)
                .Select(closure => new Closure(closure.From, closure.To, closure.Reason))
                .ToListAsync(cancellationToken),
            await db.Calls.AsNoTracking()
                .Where(call => call.Status == CallStatus.Planned
                    && call.PlannedArrival < end
                    && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) > start)
                .OrderBy(call => call.PlannedArrival)
                .Select(call => new PlannedStay(
                    call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes)))
                .ToListAsync(cancellationToken));
    }
}

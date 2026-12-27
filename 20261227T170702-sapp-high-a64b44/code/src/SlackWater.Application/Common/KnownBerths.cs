using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Storage;

namespace SlackWater.Application.Common;

internal sealed class KnownBerths(IHarbourDb db)
{
    public Task<HashSet<string>> CodesAsync(CancellationToken cancellationToken) =>
        db.Berths.Select(berth => berth.Code).ToHashSetAsync(cancellationToken);
}

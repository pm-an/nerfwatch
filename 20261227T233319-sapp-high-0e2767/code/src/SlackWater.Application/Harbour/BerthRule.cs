using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;

namespace SlackWater.Application.Harbour;

/// <summary>Tells validators whether a berth code is known. The codes are read once for each request.</summary>
internal sealed class BerthRule(ISlackWaterDb db)
{
    private HashSet<string>? _codes;

    public async Task<bool> ExistsAsync(string code, CancellationToken cancellationToken)
    {
        _codes ??= await db.Berths.Select(berth => berth.Code).ToHashSetAsync(cancellationToken);
        return _codes.Contains(code);
    }
}

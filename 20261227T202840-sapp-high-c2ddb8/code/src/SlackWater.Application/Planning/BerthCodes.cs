using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Storage;

namespace SlackWater.Application.Planning;

/// <summary>Reads the berth codes once, however many stays a request has.</summary>
internal sealed class BerthCodes(ISlackWaterDb db)
{
    private List<string>? codes;

    public async Task<bool> KnowsAsync(string code, CancellationToken cancellationToken)
    {
        codes ??= await db.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);
        return codes.Contains(code);
    }
}

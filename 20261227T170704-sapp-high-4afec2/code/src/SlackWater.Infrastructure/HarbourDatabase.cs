using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;

namespace SlackWater.Infrastructure;

public sealed class HarbourDatabase(HarbourDbContext context)
{
    public Task<bool> AnswersAsync(CancellationToken cancellationToken) => context.Database.CanConnectAsync(cancellationToken);

    /// <summary>Brings the schema up to date and fills an empty harbour. Safe when several instances start at once.</summary>
    public async Task PrepareAsync(CancellationToken cancellationToken)
    {
        await context.Database.MigrateAsync(cancellationToken);
        await context.ChangeAsync(SeedAsync, cancellationToken);
    }

    private async Task<Result<string>> SeedAsync(CancellationToken cancellationToken)
    {
        if (!await context.Berths.AnyAsync(cancellationToken))
        {
            context.Berths.AddRange(HarbourSeed.Berths);
            context.Rules.AddRange(HarbourSeed.Rules);
            context.Tides.AddRange(HarbourSeed.Tides);
        }

        return nameof(HarbourSeed);
    }
}

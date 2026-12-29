using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Common;
using SlackWater.Infrastructure.Persistence;

namespace SlackWater.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? connectionString) => services
        .AddDbContext<SlackWaterDbContext>(options => options.UseNpgsql(connectionString))
        .AddScoped<ISlackWaterDb>(provider => provider.GetRequiredService<SlackWaterDbContext>());

    /// <summary>Brings the schema up to date and adds the seed to an empty database.</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SlackWaterDbContext>();
        await db.Database.MigrateAsync(cancellationToken);

        // Several instances may start at the same moment, and only one of them may find the database empty.
        await using var change = await db.BeginHarbourChangeAsync(cancellationToken);
        await HarbourSeed.AddToEmptyAsync(db, cancellationToken);
        await change.CommitAsync(cancellationToken);
    }
}

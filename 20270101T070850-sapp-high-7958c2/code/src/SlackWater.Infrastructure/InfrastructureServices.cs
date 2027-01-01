using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Data;

namespace SlackWater.Infrastructure;

public static class InfrastructureServices
{
    private const string ConnectionName = "SlackWater";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services) => services
        .AddDbContext<HarbourDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionName)))
        .AddScoped<IHarbourDb>(provider => provider.GetRequiredService<HarbourDbContext>());

    /// <summary>Brings the database up to date and gives an empty one the seed.</summary>
    public static async Task PrepareDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HarbourDbContext>();
        await db.Database.MigrateAsync(cancellationToken);

        await using var transaction = await db.BeginExclusiveAsync(cancellationToken);
        if (!await db.Berths.AnyAsync(cancellationToken))
        {
            db.Berths.AddRange(HarbourSeed.Berths);
            db.Rules.Add(HarbourSeed.Rules);
            db.TidePoints.AddRange(HarbourSeed.TidePoints);
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}

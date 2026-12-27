using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Data;

namespace SlackWater.Infrastructure;

public static class DatabaseSetup
{
    private const string ConnectionName = "SlackWater";
    private const string MissingConnection = "The connection string ConnectionStrings__SlackWater is not set.";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services) =>
        services
            .AddDbContext<HarbourDbContext>((provider, options) => options.UseNpgsql(
                provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionName)
                ?? throw new InvalidOperationException(MissingConnection)))
            .AddScoped<IHarbourDb>(provider => provider.GetRequiredService<HarbourDbContext>());

    /// <summary>Applies the migrations and gives an empty database the seed.</summary>
    public static async Task PrepareDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HarbourDbContext>();
        await db.Database.MigrateAsync(cancellationToken);

        // Under the lock, so that instances that start together seed only once.
        await using var transaction = await db.BeginExclusiveAsync(cancellationToken);
        if (!await db.Berths.AnyAsync(cancellationToken))
        {
            db.Berths.AddRange(HarbourSeed.Berths());
            db.Rules.Add(HarbourSeed.Rules());
            db.Tides.AddRange(HarbourSeed.Tides());
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}

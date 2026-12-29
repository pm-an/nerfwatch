using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Data;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<HarbourDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IHarbourStore>(provider => provider.GetRequiredService<HarbourDbContext>());
        return services;
    }

    /// <summary>Applies the migrations, then fills a database that has no harbour yet.</summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<HarbourDbContext>();
        await database.Database.MigrateAsync(cancellationToken);

        // Several replicas may start at once; the lock lets one of them seed.
        await using var transaction = await database.BeginExclusiveAsync(cancellationToken);
        if (await database.Berths.AnyAsync(cancellationToken))
        {
            return;
        }

        database.Berths.AddRange(Seed.Berths());
        database.Rules.Add(Seed.Rules());
        database.Tides.AddRange(Seed.Tides());
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}

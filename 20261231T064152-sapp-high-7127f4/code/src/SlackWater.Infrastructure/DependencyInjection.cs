using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Common;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionName = "SlackWater";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString(ConnectionName)
            ?? throw new InvalidOperationException($"The connection string {ConnectionName} is missing.");
        return services
            .AddDbContext<HarbourDbContext>(options => options.UseNpgsql(connection))
            .AddScoped<IHarbourDb>(provider => provider.GetRequiredService<HarbourDbContext>());
    }

    public static async Task MigrateHarbourAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<HarbourDbContext>().Database.MigrateAsync(cancellationToken);
    }
}

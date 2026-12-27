using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SlackWater.Application.Harbour;

namespace SlackWater.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        // A day added to a time follows the time zone of the session, so a zone with summer time would move departures.
        var settings = new NpgsqlConnectionStringBuilder(connectionString) { Timezone = "UTC" };
        services.AddDbContext<HarbourDbContext>(options => options.UseNpgsql(settings.ConnectionString));
        services.AddScoped<IHarbourStore>(provider => provider.GetRequiredService<HarbourDbContext>());
        services.AddScoped<HarbourDatabase>();
        return services;
    }
}

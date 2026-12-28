using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Common;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionName = "SlackWater";
    private const string MissingConnection = "The connection string 'SlackWater' is not configured.";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services) => services
        .AddDbContext<SlackWaterDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionName)
                ?? throw new InvalidOperationException(MissingConnection)))
        .AddScoped<ISlackWaterDb>(provider => provider.GetRequiredService<SlackWaterDbContext>())
        .AddScoped<DatabaseStartup>();
}

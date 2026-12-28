using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Common;

namespace SlackWater.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString) =>
        services
            .AddDbContext<SlackWaterDb>(options => options.UseNpgsql(connectionString))
            .AddScoped<ISlackWaterDb>(provider => provider.GetRequiredService<SlackWaterDb>())
            .AddScoped<DatabaseSetup>();
}

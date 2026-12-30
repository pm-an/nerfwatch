using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application;
using SlackWater.Infrastructure.Persistence;

namespace SlackWater.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString) => services
        .AddDbContext<SlackWaterDbContext>(options => options.UseNpgsql(connectionString))
        .AddScoped<ISlackWaterDb>(provider => provider.GetRequiredService<SlackWaterDbContext>());
}

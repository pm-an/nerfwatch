using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.DayPlans;
using SlackWater.Application.Harbour;
using SlackWater.Application.Health;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CallJournal>(includeInternalTypes: true);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IVisitPlanner, VisitPlanner>();
        services.AddSingleton<IDayPlanner, DayPlanner>();
        services.AddScoped<HarbourReader>();
        services.AddScoped<CallJournal>();
        services.AddScoped<PlanWriter>();

        services.AddScoped<CreateCallHandler>();
        services.AddScoped<GetSuggestionHandler>();
        services.AddScoped<PlanCallHandler>();
        services.AddScoped<CancelCallHandler>();
        services.AddScoped<GetHistoryHandler>();
        services.AddScoped<GetBoardHandler>();
        services.AddScoped<AddClosureHandler>();
        services.AddScoped<ProposeDayPlanHandler>();
        services.AddScoped<SaveDayPlanHandler>();
        services.AddScoped<CheckHealthHandler>();
        return services;
    }
}

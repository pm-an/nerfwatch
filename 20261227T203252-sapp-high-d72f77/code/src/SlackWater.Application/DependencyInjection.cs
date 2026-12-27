using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.DayPlans;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true)
        .AddSingleton(TimeProvider.System)
        .AddSingleton<IVisitPlanner, VisitPlanner>()
        .AddSingleton<IDayPlanner, DayPlanner>()
        .AddScoped<HarbourReader>()
        .AddScoped<CreateCallHandler>()
        .AddScoped<GetSuggestionHandler>()
        .AddScoped<PlanCallHandler>()
        .AddScoped<CancelCallHandler>()
        .AddScoped<GetHistoryHandler>()
        .AddScoped<GetBoardHandler>()
        .AddScoped<AddClosureHandler>()
        .AddScoped<ProposeDayPlanHandler>()
        .AddScoped<SaveDayPlanHandler>();
}

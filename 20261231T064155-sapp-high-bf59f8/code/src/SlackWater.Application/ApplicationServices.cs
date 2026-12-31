using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.DayPlans;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddValidatorsFromAssembly(typeof(ApplicationServices).Assembly)
        .AddSingleton(TimeProvider.System)
        .AddSingleton<IVisitPlanner, VisitPlanner>()
        .AddSingleton<IDayPlanner, DayPlanner>()
        .AddScoped<HarbourReader>()
        .AddScoped<CallHistory>()
        .AddScoped<GetBoardHandler>()
        .AddScoped<CreateCallHandler>()
        .AddScoped<GetSuggestionHandler>()
        .AddScoped<PlanCallHandler>()
        .AddScoped<CancelCallHandler>()
        .AddScoped<GetCallHistoryHandler>()
        .AddScoped<AddClosureHandler>()
        .AddScoped<GetDayPlanHandler>()
        .AddScoped<SaveDayPlanHandler>();
}

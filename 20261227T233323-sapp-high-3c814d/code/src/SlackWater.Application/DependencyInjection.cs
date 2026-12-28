using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddSingleton(TimeProvider.System)
        .AddSingleton<IVisitPlanner, VisitPlanner>()
        .AddSingleton<IDayPlanner, DayPlanner>()
        .AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly)
        .AddScoped<CallJournal>()
        .AddScoped<HarbourReader>()
        .AddScoped<CreateCallHandler>()
        .AddScoped<PlanCallHandler>()
        .AddScoped<CancelCallHandler>()
        .AddScoped<GetSuggestionHandler>()
        .AddScoped<GetHistoryHandler>()
        .AddScoped<GetBoardHandler>()
        .AddScoped<AddClosureHandler>()
        .AddScoped<GetDayPlanHandler>()
        .AddScoped<SaveDayPlanHandler>();
}

using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.DayPlanning;
using SlackWater.Application.Harbour;
using SlackWater.Application.Health;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddSingleton(TimeProvider.System)
            .AddSingleton<IVisitPlanner, VisitPlanner>()
            .AddSingleton<IDayPlanner, DayPlanner>()
            .AddValidatorsFromAssemblyContaining<CreateCallValidator>()
            .AddScoped<HarbourLoader>()
            .AddScoped<CallRecorder>()
            .AddScoped<GetBoardHandler>()
            .AddScoped<CreateCallHandler>()
            .AddScoped<GetSuggestionHandler>()
            .AddScoped<PlanCallHandler>()
            .AddScoped<CancelCallHandler>()
            .AddScoped<GetHistoryHandler>()
            .AddScoped<AddClosureHandler>()
            .AddScoped<GetDayPlanHandler>()
            .AddScoped<SaveDayPlanHandler>()
            .AddScoped<CheckHealthHandler>();
}

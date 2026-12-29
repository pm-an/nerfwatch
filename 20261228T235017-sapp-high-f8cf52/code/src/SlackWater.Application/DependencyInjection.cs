using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Data;
using SlackWater.Application.DayPlans;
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
            .AddScoped<ChangeRecorder>()
            .AddScoped<HarbourReader>()
            .AddScoped<PlanSaver>()
            .AddScoped<CreateCallHandler>()
            .AddScoped<PlanCallHandler>()
            .AddScoped<CancelCallHandler>()
            .AddScoped<GetSuggestionHandler>()
            .AddScoped<GetHistoryHandler>()
            .AddScoped<GetBoardHandler>()
            .AddScoped<AddClosureHandler>()
            .AddScoped<ProposeDayPlanHandler>()
            .AddScoped<SaveDayPlanHandler>()
            .AddScoped<CheckHealthHandler>();
}

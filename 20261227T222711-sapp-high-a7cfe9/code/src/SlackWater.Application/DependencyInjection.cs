using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;
using SlackWater.Application.Health;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddValidatorsFromAssemblyContaining<CreateCallValidator>()
        .AddSingleton(TimeProvider.System)
        .AddSingleton<IVisitPlanner, VisitPlanner>()
        .AddSingleton<IDayPlanner, DayPlanner>()
        .AddScoped<HarbourReader>()
        .AddScoped<CallJournal>()
        .AddScoped<CreateCallHandler>()
        .AddScoped<PlanCallHandler>()
        .AddScoped<CancelCallHandler>()
        .AddScoped<GetSuggestionHandler>()
        .AddScoped<GetCallHistoryHandler>()
        .AddScoped<GetBoardHandler>()
        .AddScoped<AddClosureHandler>()
        .AddScoped<ProposeDayPlanHandler>()
        .AddScoped<SaveDayPlanHandler>()
        .AddScoped<CheckHealthHandler>();
}

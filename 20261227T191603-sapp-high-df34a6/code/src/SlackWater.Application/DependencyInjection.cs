using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.DayPlans;
using SlackWater.Application.Harbours;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddSingleton(TimeProvider.System)
            .AddSingleton<IVisitPlanner, VisitPlanner>()
            .AddSingleton<IDayPlanner, DayPlanner>()
            .AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly)
            .AddScoped<HarbourReader>()
            .AddScoped<StaySaver>()
            .AddScoped<GetBoardHandler>()
            .AddScoped<CreateCallHandler>()
            .AddScoped<SuggestSlotHandler>()
            .AddScoped<PlanCallHandler>()
            .AddScoped<CancelCallHandler>()
            .AddScoped<GetCallHistoryHandler>()
            .AddScoped<AddClosureHandler>()
            .AddScoped<ProposeDayPlanHandler>()
            .AddScoped<SaveDayPlanHandler>();
}

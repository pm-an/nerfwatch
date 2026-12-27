using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.DayPlans;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddSingleton(TimeProvider.System)
            .AddSingleton<IVisitPlanner, VisitPlanner>()
            .AddSingleton<IDayPlanner, DayPlanner>()
            .AddValidatorsFromAssembly(typeof(ApplicationServices).Assembly)
            .AddScoped<CallJournal>()
            .AddScoped<StaySaver>()
            .AddScoped<CreateCallHandler>()
            .AddScoped<GetSuggestionHandler>()
            .AddScoped<PlanCallHandler>()
            .AddScoped<CancelCallHandler>()
            .AddScoped<GetHistoryHandler>()
            .AddScoped<AddClosureHandler>()
            .AddScoped<GetBoardHandler>()
            .AddScoped<ProposeDayPlanHandler>()
            .AddScoped<SaveDayPlanHandler>();
}

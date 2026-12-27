using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Data;
using SlackWater.Application.DayPlans;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddValidatorsFromAssemblyContaining<CreateCallValidator>()
            .AddSingleton<IVisitPlanner, VisitPlanner>()
            .AddSingleton<IDayPlanner, DayPlanner>()
            .AddScoped<HarbourReader>()
            .AddScoped<CallLog>()
            .AddScoped<StaySaver>()
            .AddScoped<CreateCallHandler>()
            .AddScoped<GetSuggestionHandler>()
            .AddScoped<GetHistoryHandler>()
            .AddScoped<PlanCallHandler>()
            .AddScoped<CancelCallHandler>()
            .AddScoped<GetBoardHandler>()
            .AddScoped<AddClosureHandler>()
            .AddScoped<GetDayPlanHandler>()
            .AddScoped<SaveDayPlanHandler>();
}

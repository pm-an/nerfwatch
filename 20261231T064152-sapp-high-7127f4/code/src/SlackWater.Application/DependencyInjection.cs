using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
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
            .AddScoped<StayWriter>()
            .AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true)
            .AddScoped(typeof(UseCase<,>))
            .AddScoped<IHandler<GetBoardQuery, BoardResponse>, GetBoardHandler>()
            .AddScoped<IHandler<CreateCallCommand, CallResponse>, CreateCallHandler>()
            .AddScoped<IHandler<GetSuggestionQuery, SuggestionResponse>, GetSuggestionHandler>()
            .AddScoped<IHandler<PlanCallCommand, CallResponse>, PlanCallHandler>()
            .AddScoped<IHandler<CancelCallCommand, CallResponse>, CancelCallHandler>()
            .AddScoped<IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>, GetHistoryHandler>()
            .AddScoped<IHandler<AddClosureCommand, AddClosureResponse>, AddClosureHandler>()
            .AddScoped<IHandler<ProposeDayPlanQuery, DayPlanResponse>, ProposeDayPlanHandler>()
            .AddScoped<IHandler<SaveDayPlanCommand, SaveDayPlanResponse>, SaveDayPlanHandler>();
}

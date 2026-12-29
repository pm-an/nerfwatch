using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlan;
using SlackWater.Application.Harbours;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddSingleton(TimeProvider.System)
        .AddSingleton<IVisitPlanner, VisitPlanner>()
        .AddSingleton<IDayPlanner, DayPlanner>()
        .AddScoped<HarbourReader>()
        .AddScoped<StaySaver>()
        .AddValidatorsFromAssemblyContaining<CreateCallValidator>()
        .AddScoped(typeof(UseCase<,>))
        .AddScoped<IHandler<GetBoardQuery, BoardResponse>, GetBoardHandler>()
        .AddScoped<IHandler<CreateCallCommand, CallResponse>, CreateCallHandler>()
        .AddScoped<IHandler<SuggestSlotQuery, SuggestionResponse>, SuggestSlotHandler>()
        .AddScoped<IHandler<PlanCallCommand, CallResponse>, PlanCallHandler>()
        .AddScoped<IHandler<CancelCallCommand, CallResponse>, CancelCallHandler>()
        .AddScoped<IHandler<GetHistoryQuery, List<EventResponse>>, GetHistoryHandler>()
        .AddScoped<IHandler<AddClosureCommand, AddClosureResponse>, AddClosureHandler>()
        .AddScoped<IHandler<ProposeDayPlanQuery, DayPlanResponse>, ProposeDayPlanHandler>()
        .AddScoped<IHandler<SaveDayPlanCommand, SaveDayPlanResponse>, SaveDayPlanHandler>();
}

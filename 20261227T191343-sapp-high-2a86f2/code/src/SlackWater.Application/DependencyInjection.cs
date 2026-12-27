using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Calls.CancelCall;
using SlackWater.Application.Calls.CreateCall;
using SlackWater.Application.Calls.GetHistory;
using SlackWater.Application.Calls.PlanCall;
using SlackWater.Application.Calls.SuggestSlot;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;
using SlackWater.Application.DayPlans.ProposeDayPlan;
using SlackWater.Application.DayPlans.SaveDayPlan;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddSingleton<IVisitPlanner, VisitPlanner>()
        .AddSingleton<IDayPlanner, DayPlanner>()
        .AddScoped<StaySaver>()
        .AddScoped<IHandler<CancelCallCommand, CallResponse>, CancelCallHandler>()
        .AddScoped<IHandler<SuggestSlotQuery, SuggestionResponse>, SuggestSlotHandler>()
        .AddScoped<IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>, GetHistoryHandler>()
        .AddScoped<IHandler<ProposeDayPlanQuery, DayPlanResponse>, ProposeDayPlanHandler>()
        .AddValidated<CreateCallCommand, CallResponse, CreateCallHandler, CreateCallValidator>()
        .AddValidated<PlanCallCommand, CallResponse, PlanCallHandler, PlanCallValidator>()
        .AddValidated<GetBoardQuery, BoardResponse, GetBoardHandler, GetBoardValidator>()
        .AddValidated<AddClosureCommand, AddClosureResponse, AddClosureHandler, AddClosureValidator>()
        .AddValidated<SaveDayPlanCommand, SaveDayPlanResponse, SaveDayPlanHandler, SaveDayPlanValidator>();

    private static IServiceCollection AddValidated<TRequest, TResponse, THandler, TValidator>(this IServiceCollection services)
        where THandler : class, IHandler<TRequest, TResponse>
        where TValidator : class, IValidator<TRequest> => services
        .AddScoped<THandler>()
        .AddScoped<IValidator<TRequest>, TValidator>()
        .AddScoped<IHandler<TRequest, TResponse>>(provider => new ValidatingHandler<TRequest, TResponse>(
            provider.GetRequiredService<THandler>(),
            provider.GetRequiredService<IValidator<TRequest>>()));
}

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
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddSingleton<IVisitPlanner, VisitPlanner>()
            .AddSingleton<IDayPlanner, DayPlanner>()
            .AddScoped<StayWriter>()
            .AddValidated<CreateCallCommand, CallResponse, CreateCallHandler, CreateCallValidator>()
            .AddScoped<IHandler<GetSuggestionQuery, SuggestionResponse>, GetSuggestionHandler>()
            .AddScoped<IHandler<PlanCallCommand, CallResponse>, PlanCallHandler>()
            .AddScoped<IHandler<CancelCallCommand, CallResponse>, CancelCallHandler>()
            .AddScoped<IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>, GetHistoryHandler>()
            .AddValidated<GetBoardQuery, BoardResponse, GetBoardHandler, GetBoardValidator>()
            .AddValidated<AddClosureCommand, AddClosureResponse, AddClosureHandler, AddClosureValidator>()
            .AddScoped<IHandler<GetDayPlanQuery, DayPlanResponse>, GetDayPlanHandler>()
            .AddValidated<SaveDayPlanCommand, SaveDayPlanResponse, SaveDayPlanHandler, SaveDayPlanValidator>()
            .AddScoped<IHandler<CheckHealthQuery, HealthyResponse>, CheckHealthHandler>();

    private static IServiceCollection AddValidated<TRequest, TResponse, THandler, TValidator>(this IServiceCollection services)
        where TResponse : notnull
        where THandler : class, IHandler<TRequest, TResponse>
        where TValidator : class, IValidator<TRequest> =>
        services
            .AddSingleton<IValidator<TRequest>, TValidator>()
            .AddScoped<THandler>()
            .AddScoped<IHandler<TRequest, TResponse>, ValidatedHandler<TRequest, TResponse, THandler>>();
}

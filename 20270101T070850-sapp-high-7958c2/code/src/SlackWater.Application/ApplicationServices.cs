using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.DayPlans;
using SlackWater.Application.Health;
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
        .AddScoped<IHandler<GetSuggestionQuery, SuggestionResponse>, GetSuggestionHandler>()
        .AddScoped<IHandler<PlanCallCommand, CallResponse>, PlanCallHandler>()
        .AddScoped<IHandler<CancelCallCommand, CallResponse>, CancelCallHandler>()
        .AddScoped<IHandler<GetHistoryQuery, EventResponse[]>, GetHistoryHandler>()
        .AddScoped<IHandler<ProposeDayPlanQuery, DayPlanResponse>, ProposeDayPlanHandler>()
        .AddScoped<IHandler<CheckHealthQuery, HealthyResponse>, CheckHealthHandler>()
        .AddValidated<CreateCallCommand, CallResponse, CreateCallHandler, CreateCallValidator>()
        .AddValidated<AddClosureCommand, AddClosureResponse, AddClosureHandler, AddClosureValidator>()
        .AddValidated<GetBoardQuery, BoardResponse, GetBoardHandler, GetBoardValidator>()
        .AddValidated<SaveDayPlanCommand, SaveDayPlanResponse, SaveDayPlanHandler, SaveDayPlanValidator>();

    private static IServiceCollection AddValidated<TRequest, TResponse, THandler, TValidator>(this IServiceCollection services)
        where THandler : class, IHandler<TRequest, TResponse>
        where TValidator : class, IValidator<TRequest> => services
        .AddSingleton<IValidator<TRequest>, TValidator>()
        .AddScoped<THandler>()
        .AddScoped<IHandler<TRequest, TResponse>>(provider => new ValidatingHandler<TRequest, TResponse>(
            provider.GetRequiredService<IValidator<TRequest>>(),
            provider.GetRequiredService<THandler>()));
}

using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.DayPlans;
using SlackWater.Application.Harbours;
using SlackWater.Application.Health;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IVisitPlanner, VisitPlanner>();
        services.AddSingleton<IDayPlanner, DayPlanner>();
        services.AddScoped<HarbourReader>();
        services.AddScoped<StaySaver>();
        services.AddUseCase<GetBoardQuery, BoardResponse, GetBoardHandler, GetBoardValidator>();
        services.AddUseCase<CreateCallCommand, CallResponse, CreateCallHandler, CreateCallValidator>();
        services.AddUseCase<PlanCallCommand, CallResponse, PlanCallHandler, PlanCallValidator>();
        services.AddUseCase<AddClosureCommand, AddClosureResponse, AddClosureHandler, AddClosureValidator>();
        services.AddUseCase<SaveDayPlanCommand, SaveDayPlanResponse, SaveDayPlanHandler, SaveDayPlanValidator>();
        services.AddScoped<IHandler<GetSuggestionQuery, SuggestionResponse>, GetSuggestionHandler>();
        services.AddScoped<IHandler<CancelCallCommand, CallResponse>, CancelCallHandler>();
        services.AddScoped<IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>, GetHistoryHandler>();
        services.AddScoped<IHandler<ProposeDayPlanQuery, DayPlanResponse>, ProposeDayPlanHandler>();
        services.AddScoped<IHandler<CheckHealthQuery, HealthResponse>, CheckHealthHandler>();
        return services;
    }

    private static void AddUseCase<TRequest, TResponse, THandler, TValidator>(this IServiceCollection services)
        where THandler : class, IHandler<TRequest, TResponse>
        where TValidator : class, IValidator<TRequest>
    {
        services.AddScoped<IValidator<TRequest>, TValidator>();
        services.AddScoped<THandler>();
        services.AddScoped<IHandler<TRequest, TResponse>>(provider => new ValidatingHandler<TRequest, TResponse>(
            provider.GetRequiredService<IValidator<TRequest>>(), provider.GetRequiredService<THandler>()));
    }
}

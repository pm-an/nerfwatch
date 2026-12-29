using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IVisitPlanner, VisitPlanner>();
        services.AddSingleton<IDayPlanner, DayPlanner>();
        services.AddValidatorsFromAssemblyContaining<CreateCallValidator>(includeInternalTypes: true);

        services.AddUseCase<CreateCallCommand, CallResponse, CreateCallHandler>();
        services.AddUseCase<PlanCallCommand, CallResponse, PlanCallHandler>();
        services.AddUseCase<CancelCallCommand, CallResponse, CancelCallHandler>();
        services.AddUseCase<GetSuggestionQuery, SuggestionResponse, GetSuggestionHandler>();
        services.AddUseCase<GetHistoryQuery, IReadOnlyList<EventResponse>, GetHistoryHandler>();
        services.AddUseCase<AddClosureCommand, AddClosureResponse, AddClosureHandler>();
        services.AddUseCase<GetBoardQuery, BoardResponse, GetBoardHandler>();
        services.AddUseCase<GetDayPlanQuery, DayPlanResponse, GetDayPlanHandler>();
        services.AddUseCase<SaveDayPlanCommand, SaveDayPlanResponse, SaveDayPlanHandler>();
        return services;
    }

    private static void AddUseCase<TRequest, TResponse, THandler>(this IServiceCollection services)
        where THandler : class, IHandler<TRequest, TResponse>
    {
        services.AddScoped<THandler>();
        services.AddScoped<IHandler<TRequest, TResponse>>(provider => new ValidatingHandler<TRequest, TResponse>(
            provider.GetServices<IValidator<TRequest>>(),
            provider.GetRequiredService<THandler>()));
    }
}

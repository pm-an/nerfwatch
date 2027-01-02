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
            .AddSingleton(TimeProvider.System)
            .AddSingleton<IVisitPlanner, VisitPlanner>()
            .AddSingleton<IDayPlanner, DayPlanner>()
            .AddScoped<HarbourReader>()
            .AddScoped<StaySaver>()
            .AddUseCase<CreateCallCommand, CallResponse, CreateCallHandler, CreateCallValidator>()
            .AddUseCase<PlanCallCommand, CallResponse, PlanCallHandler, PlanCallValidator>()
            .AddUseCase<AddClosureCommand, AddClosureResponse, AddClosureHandler, AddClosureValidator>()
            .AddUseCase<GetBoardQuery, BoardResponse, GetBoardHandler, GetBoardValidator>()
            .AddUseCase<SaveDayPlanCommand, SaveDayPlanResponse, SaveDayPlanHandler, SaveDayPlanValidator>()
            .AddScoped<IHandler<CancelCallCommand, CallResponse>, CancelCallHandler>()
            .AddScoped<IHandler<GetSuggestionQuery, SuggestionResponse>, GetSuggestionHandler>()
            .AddScoped<IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>, GetHistoryHandler>()
            .AddScoped<IHandler<ProposeDayPlanQuery, DayPlanResponse>, ProposeDayPlanHandler>()
            .AddScoped<IHandler<CheckHealthQuery, HealthyResponse>, CheckHealthHandler>();

    private static IServiceCollection AddUseCase<TRequest, TAnswer, THandler, TValidator>(this IServiceCollection services)
        where TAnswer : class
        where THandler : class, IHandler<TRequest, TAnswer>
        where TValidator : class, IValidator<TRequest> =>
        services
            .AddSingleton<IValidator<TRequest>, TValidator>()
            .AddScoped<THandler>()
            .AddScoped<IHandler<TRequest, TAnswer>>(provider => new ValidatingHandler<TRequest, TAnswer>(
                provider.GetRequiredService<IValidator<TRequest>>(),
                provider.GetRequiredService<THandler>()));
}

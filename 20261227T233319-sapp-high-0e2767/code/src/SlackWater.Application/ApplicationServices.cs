using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddSingleton(TimeProvider.System)
            .AddSingleton<IVisitPlanner, VisitPlanner>()
            .AddSingleton<IDayPlanner, DayPlanner>()
            .AddScoped<HarbourReader>()
            .AddScoped<BerthRule>()
            .AddScoped<StaySaver>()
            .AddUseCase<GetBoardQuery, BoardResponse, GetBoardHandler, GetBoardValidator>()
            .AddUseCase<CreateCallCommand, CallResponse, CreateCallHandler, CreateCallValidator>()
            .AddUseCase<PlanCallCommand, CallResponse, PlanCallHandler, PlanCallValidator>()
            .AddUseCase<AddClosureCommand, AddClosureResponse, AddClosureHandler, AddClosureValidator>()
            .AddUseCase<SaveDayPlanCommand, SaveDayPlanResponse, SaveDayPlanHandler, SaveDayPlanValidator>()
            .AddScoped<IRequestHandler<CancelCallCommand, CallResponse>, CancelCallHandler>()
            .AddScoped<IRequestHandler<GetSuggestionQuery, SuggestionResponse>, GetSuggestionHandler>()
            .AddScoped<IRequestHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>, GetHistoryHandler>()
            .AddScoped<IRequestHandler<GetDayPlanQuery, DayPlanResponse>, GetDayPlanHandler>();

    private static IServiceCollection AddUseCase<TRequest, TResponse, THandler, TValidator>(this IServiceCollection services)
        where THandler : class, IRequestHandler<TRequest, TResponse>
        where TValidator : class, IValidator<TRequest> =>
        services
            .AddScoped<THandler>()
            .AddScoped<IValidator<TRequest>, TValidator>()
            .AddScoped<IRequestHandler<TRequest, TResponse>>(provider => new ValidatingHandler<TRequest, TResponse>(
                provider.GetRequiredService<IValidator<TRequest>>(),
                provider.GetRequiredService<THandler>()));
}

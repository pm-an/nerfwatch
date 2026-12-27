using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IVisitPlanner, VisitPlanner>();
        services.AddSingleton<IDayPlanner, DayPlanner>();
        services.AddScoped<StaySaver>();

        services.AddScoped<IRequestHandler<GetSuggestionQuery, SuggestionResponse>, GetSuggestionHandler>();
        services.AddScoped<IRequestHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>, GetHistoryHandler>();
        services.AddScoped<IRequestHandler<ProposeDayPlanQuery, DayPlanResponse>, ProposeDayPlanHandler>();
        services.AddScoped<IRequestHandler<CancelCallCommand, CallResponse>, CancelCallHandler>();
        services.AddScoped<IRequestHandler<PlanCallCommand, CallResponse>, PlanCallHandler>();
        services.AddValidated<GetBoardQuery, BoardResponse, GetBoardHandler, GetBoardValidator>();
        services.AddValidated<CreateCallCommand, CallResponse, CreateCallHandler, CreateCallValidator>();
        services.AddValidated<AddClosureCommand, AddClosureResponse, AddClosureHandler, AddClosureValidator>();
        services.AddValidated<SaveDayPlanCommand, SaveDayPlanResponse, SaveDayPlanHandler, SaveDayPlanValidator>();
        return services;
    }

    private static void AddValidated<TRequest, TResponse, THandler, TValidator>(this IServiceCollection services)
        where TResponse : class
        where THandler : class, IRequestHandler<TRequest, TResponse>
        where TValidator : class, IValidator<TRequest>
    {
        services.AddSingleton<IValidator<TRequest>, TValidator>();
        services.AddScoped<THandler>();
        services.AddScoped<IRequestHandler<TRequest, TResponse>>(provider => new ValidatingHandler<TRequest, TResponse>(
            provider.GetRequiredService<IValidator<TRequest>>(),
            provider.GetRequiredService<THandler>()));
    }
}

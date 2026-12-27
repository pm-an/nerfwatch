using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddSingleton<IVisitPlanner, VisitPlanner>()
        .AddSingleton<IDayPlanner, DayPlanner>()
        .AddScoped<HarbourReader>()
        .AddScoped<KnownBerths>()
        .AddScoped<StayKeeper>()
        .AddValidated<CreateCallCommand, CallResponse, CreateCallHandler, CreateCallValidator>()
        .AddValidated<PlanCallCommand, CallResponse, PlanCallHandler, PlanCallValidator>()
        .AddValidated<AddClosureCommand, AddClosureResponse, AddClosureHandler, AddClosureValidator>()
        .AddValidated<SaveDayPlanCommand, SaveDayPlanResponse, SaveDayPlanHandler, SaveDayPlanValidator>()
        .AddValidated<GetBoardQuery, BoardResponse, GetBoardHandler, GetBoardValidator>()
        .AddScoped<IHandler<CancelCallCommand, CallResponse>, CancelCallHandler>()
        .AddScoped<IHandler<GetSuggestionQuery, SuggestionResponse>, GetSuggestionHandler>()
        .AddScoped<IHandler<GetHistoryQuery, EventResponse[]>, GetHistoryHandler>()
        .AddScoped<IHandler<ProposeDayPlanQuery, DayPlanResponse>, ProposeDayPlanHandler>();

    private static IServiceCollection AddValidated<TRequest, TResponse, THandler, TValidator>(this IServiceCollection services)
        where TResponse : class
        where THandler : class, IHandler<TRequest, TResponse>
        where TValidator : class, IValidator<TRequest> => services
        .AddScoped<THandler>()
        .AddScoped<IValidator<TRequest>, TValidator>()
        .AddScoped<IHandler<TRequest, TResponse>>(provider => new ValidatingHandler<TRequest, TResponse>(
            provider.GetRequiredService<IValidator<TRequest>>(), provider.GetRequiredService<THandler>()));
}

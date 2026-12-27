using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;
using SlackWater.Application.Planning;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IVisitPlanner, VisitPlanner>();
        services.AddSingleton<IDayPlanner, DayPlanner>();
        services.AddScoped<HarbourReader>();
        services.AddScoped<CallJournal>();
        services.AddScoped<StaySaver>();
        services.AddScoped<BerthCodes>();
        services.AddValidatorsFromAssemblyContaining<StaySaver>(includeInternalTypes: true);
        return services
            .AddUseCase<GetBoardQuery, BoardResponse, GetBoardHandler>()
            .AddUseCase<CreateCallCommand, CallResponse, CreateCallHandler>()
            .AddUseCase<SuggestSlotQuery, SuggestionResponse, SuggestSlotHandler>()
            .AddUseCase<PlanCallCommand, CallResponse, PlanCallHandler>()
            .AddUseCase<CancelCallCommand, CallResponse, CancelCallHandler>()
            .AddUseCase<GetCallHistoryQuery, IReadOnlyList<EventResponse>, GetCallHistoryHandler>()
            .AddUseCase<AddClosureCommand, AddClosureResponse, AddClosureHandler>()
            .AddUseCase<ProposeDayPlanQuery, DayPlanResponse, ProposeDayPlanHandler>()
            .AddUseCase<SaveDayPlanCommand, SaveDayPlanResponse, SaveDayPlanHandler>();
    }

    private static IServiceCollection AddUseCase<TRequest, TResponse, THandler>(this IServiceCollection services)
        where THandler : class, IUseCase<TRequest, TResponse> =>
        services
            .AddScoped<THandler>()
            .AddScoped<IUseCase<TRequest, TResponse>>(provider => new ValidatedUseCase<TRequest, TResponse>(
                provider.GetServices<IValidator<TRequest>>(),
                provider.GetRequiredService<THandler>()));
}

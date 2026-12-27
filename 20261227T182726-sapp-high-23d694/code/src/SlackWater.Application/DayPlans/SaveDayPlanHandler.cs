using SlackWater.Application.Abstractions;

namespace SlackWater.Application.DayPlans;

internal sealed class SaveDayPlanHandler(StaySaver saver) : IHandler<SaveDayPlanCommand, SaveDayPlanResponse>
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand request, CancellationToken cancellationToken)
    {
        var saved = await saver.SaveAsync(request.Stays, cancellationToken);
        return saved.Map(calls => new SaveDayPlanResponse(calls));
    }
}

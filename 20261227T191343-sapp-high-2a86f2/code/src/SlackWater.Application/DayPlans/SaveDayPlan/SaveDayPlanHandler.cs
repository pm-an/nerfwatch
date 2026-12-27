using SlackWater.Application.Common;

namespace SlackWater.Application.DayPlans.SaveDayPlan;

internal sealed class SaveDayPlanHandler(StaySaver saver) : IHandler<SaveDayPlanCommand, SaveDayPlanResponse>
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand request, CancellationToken cancellationToken)
    {
        var saved = await saver.SaveAsync(request.Stays, cancellationToken);
        return saved.Match<Result<SaveDayPlanResponse>>(calls => new SaveDayPlanResponse(calls), failure => failure);
    }
}

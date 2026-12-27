using SlackWater.Application.Abstractions;
using SlackWater.Application.DayPlans;

namespace SlackWater.Application.Calls;

internal sealed class PlanCallHandler(StaySaver saver) : IHandler<PlanCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand request, CancellationToken cancellationToken)
    {
        var stay = new DayPlanStay(request.CallId, request.Berth, request.Arrival, request.ExpectedRevision);
        var saved = await saver.SaveAsync([stay], cancellationToken);
        return saved.Map(calls => calls[0]);
    }
}

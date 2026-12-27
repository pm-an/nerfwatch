using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;

namespace SlackWater.Application.Calls.PlanCall;

/// <summary>One call is planned as a day plan of one stay, so both follow the same rules in the same order.</summary>
internal sealed class PlanCallHandler(StaySaver saver) : IHandler<PlanCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand request, CancellationToken cancellationToken)
    {
        var stay = new DayPlanStay(request.CallId, request.Berth, request.Arrival, request.ExpectedRevision);
        var saved = await saver.SaveAsync([stay], cancellationToken);
        return saved.Match<Result<CallResponse>>(calls => calls[0], failure => failure);
    }
}

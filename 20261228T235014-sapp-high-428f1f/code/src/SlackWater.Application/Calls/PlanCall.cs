using SlackWater.Application.Common;
using SlackWater.Application.DayPlan;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed class PlanCallHandler(StaySaver stays) : IHandler<PlanCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        var stay = new DayPlanStay(command.CallId, command.Berth, command.Arrival, command.ExpectedRevision);
        var saved = await stays.SaveAsync([stay], cancellationToken);
        return saved.Match<Result<CallResponse>>(calls => calls[0], failure => failure);
    }
}

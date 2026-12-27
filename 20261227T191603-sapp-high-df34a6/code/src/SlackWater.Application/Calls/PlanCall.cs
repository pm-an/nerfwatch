using SlackWater.Application.Common;
using SlackWater.Application.Harbours;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(DayPlanStay Stay);

public sealed class PlanCallHandler(StaySaver saver)
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        var saved = await saver.SaveAsync([command.Stay], cancellationToken);
        return saved.Match<Result<CallResponse>>(calls => CallResponse.From(calls[0]), failure => failure);
    }
}

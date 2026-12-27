using SlackWater.Application.DayPlans;
using SlackWater.Application.Results;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed class PlanCallHandler(StaySaver saver)
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var saved = await saver.SaveAsync(
            [new DayPlanStay(command.CallId, command.Berth, command.Arrival, command.ExpectedRevision)], cancellationToken);
        return saved.Match<Result<CallResponse>>(calls => calls[0], failure => failure);
    }
}

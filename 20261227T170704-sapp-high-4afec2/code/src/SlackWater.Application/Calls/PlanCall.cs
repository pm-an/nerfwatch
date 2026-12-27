using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

/// <summary>Planning one ship is a day plan of one stay, with the same checks in the same order.</summary>
internal sealed class PlanCallHandler(StaySaver saver) : IRequestHandler<PlanCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand request, CancellationToken cancellationToken)
    {
        var stay = new DayPlanStay(request.CallId, request.Berth, request.Arrival, request.ExpectedRevision);
        var saved = await saver.SaveAsync([stay], cancellationToken);
        return saved.Succeeded ? saved.Value[0] : saved.Failure;
    }
}

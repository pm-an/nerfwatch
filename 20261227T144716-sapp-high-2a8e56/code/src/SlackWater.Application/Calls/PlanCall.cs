using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed class PlanCallHandler(StaySaver saver)
{
    public async Task<Outcome<CallResponse>> HandleAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        var wanted = new WantedStay(command.CallId, new Slot(command.Berth, command.Arrival), command.ExpectedRevision);
        var saved = await saver.SaveAsync([wanted], cancellationToken);
        return saved.Map(calls => calls[0]);
    }
}

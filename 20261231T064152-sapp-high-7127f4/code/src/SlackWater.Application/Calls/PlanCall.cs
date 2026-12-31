using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

internal sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator(IHarbourDb db) => RuleFor(command => command.Berth).KnownBerth(db);
}

internal sealed class PlanCallHandler(StayWriter writer) : IHandler<PlanCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand request, CancellationToken cancellationToken)
    {
        var stay = new DayPlanStay(request.CallId, request.Berth, request.Arrival, request.ExpectedRevision);
        var saved = await writer.SaveAsync([stay], cancellationToken);
        return saved.Failure is { } failure ? failure : saved.Value.Single();
    }
}

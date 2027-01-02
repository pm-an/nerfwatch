using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

internal sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator() => RuleFor(command => command.Berth).NotEmpty();
}

internal sealed class PlanCallHandler(StaySaver saver) : IHandler<PlanCallCommand, CallResponse>
{
    public async Task<Outcome<CallResponse>> HandleAsync(PlanCallCommand request, CancellationToken cancellationToken)
    {
        var saved = await saver.SaveAsync(
            [new DayPlanStay(request.CallId, request.Berth, request.Arrival, request.ExpectedRevision)], cancellationToken);
        return saved.IsSuccess ? saved.Value[0] : saved.Failure;
    }
}

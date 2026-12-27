using FluentValidation;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;

namespace SlackWater.Application.Planning;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

internal sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator(BerthCodes berths) =>
        RuleFor(command => command.Berth).MustAsync(berths.KnowsAsync).WithMessage(InputTexts.UnknownBerth);
}

internal sealed class PlanCallHandler(StaySaver saver) : IUseCase<PlanCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand request, CancellationToken cancellationToken)
    {
        var stay = new DayPlanStay(request.CallId, request.Berth, request.Arrival, request.ExpectedRevision);
        var saved = await saver.SaveAsync([stay], cancellationToken);
        return saved.Map(calls => calls[0]);
    }
}

using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator() => RuleFor(command => command.Berth).NotEmpty().Storable();
}

public sealed class PlanCallHandler(Planning planning, IValidator<PlanCallCommand> validator)
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await validator.FailureForAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var stay = new DayPlanStay(command.CallId, command.Berth, command.Arrival, command.ExpectedRevision);
        var saved = await planning.SaveAsync([stay], cancellationToken);
        return saved.Match<Result<CallResponse>>(calls => calls[0], failure => failure);
    }
}

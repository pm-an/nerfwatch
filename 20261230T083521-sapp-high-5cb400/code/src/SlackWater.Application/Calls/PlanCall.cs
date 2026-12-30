using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator(ISlackWaterDb db)
    {
        RuleFor(command => command.Berth)
            .MustAsync(async (berth, cancellationToken) => (await db.BerthCodesAsync(cancellationToken)).Contains(berth))
            .WithMessage(ErrorTexts.UnknownBerth);
    }
}

public sealed class PlanCallHandler(StayWriter writer, IValidator<PlanCallCommand> validator)
    : ValidatingHandler<PlanCallCommand, CallResponse>(validator)
{
    protected override async Task<Result<CallResponse>> ExecuteAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        var stay = new DayPlanStay(command.CallId, command.Berth, command.Arrival, command.ExpectedRevision);
        var saved = await writer.SaveAsync([stay], cancellationToken);
        return saved.Value is { } calls ? calls[0] : saved.Failure!;
    }
}

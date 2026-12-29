using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.DayPlans;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid Id, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator(IHarbourDb db)
    {
        RuleFor(command => command.Berth)
            .MustAsync((berth, cancellationToken) => db.AreKnownBerthsAsync([berth], cancellationToken))
            .WithMessage(Messages.UnknownBerth);
    }
}

public sealed class PlanCallHandler(PlanSaver saver, IValidator<PlanCallCommand> validator)
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FailureAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var stay = new DayPlanStay(command.Id, command.Berth, command.Arrival, command.ExpectedRevision);
        var saved = await saver.SaveAsync([stay], cancellationToken);
        return saved.Failure is { } failure ? failure : saved.Value!.Calls[0];
    }
}

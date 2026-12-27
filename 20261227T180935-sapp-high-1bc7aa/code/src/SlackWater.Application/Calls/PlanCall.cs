using FluentValidation;
using SlackWater.Application.Common;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator(IHarbourDb db) =>
        RuleFor(command => command.Berth)
            .MustAsync(async (berth, cancellationToken) => (await db.ReadBerthCodesAsync(cancellationToken)).Contains(berth))
            .WithMessage(ErrorTexts.UnknownBerth);
}

public sealed class PlanCallHandler(StayWriter stays, IValidator<PlanCallCommand> validator)
    : ValidatedHandler<PlanCallCommand, CallResponse>(validator)
{
    protected override async Task<Result<CallResponse>> ExecuteAsync(PlanCallCommand request, CancellationToken cancellationToken)
    {
        var stay = new NewStay(request.CallId, request.Berth, request.Arrival, request.ExpectedRevision);
        var saved = await stays.SaveAsync([stay], cancellationToken);
        return saved.Map(calls => calls[0]);
    }
}

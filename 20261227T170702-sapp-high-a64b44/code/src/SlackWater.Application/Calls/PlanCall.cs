using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

internal sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator(KnownBerths berths) => RuleFor(command => command.Berth)
        .MustAsync(async (berth, cancellationToken) => (await berths.CodesAsync(cancellationToken)).Contains(berth))
        .WithMessage(ErrorTexts.UnknownBerth);
}

internal sealed class PlanCallHandler(StayKeeper stays) : IHandler<PlanCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand request, CancellationToken cancellationToken)
    {
        var stay = new DayPlanStay(request.CallId, request.Berth, request.Arrival, request.ExpectedRevision);
        var saved = await stays.SaveAsync([stay], ErrorTexts.CallNotFound, cancellationToken);
        return saved.Match<Result<CallResponse>>(calls => calls[0], failure => failure);
    }
}

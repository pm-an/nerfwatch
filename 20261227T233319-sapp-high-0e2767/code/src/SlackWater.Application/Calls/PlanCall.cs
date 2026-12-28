using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

internal sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator(BerthRule knownBerth)
    {
        RuleFor(command => command.Berth).MustAsync(knownBerth.ExistsAsync).WithMessage(ErrorTexts.UnknownBerth);
        RuleFor(command => command.Arrival).SupportedTime();
    }
}

internal sealed class PlanCallHandler(StaySaver saver) : IRequestHandler<PlanCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand request, CancellationToken cancellationToken)
    {
        var stay = new RequestedStay(request.CallId, new Slot(request.Berth, request.Arrival), request.ExpectedRevision);
        var saved = await saver.SaveAsync([stay], cancellationToken);
        return saved.Match<Result<CallResponse>>(calls => calls[0], failure => failure);
    }
}

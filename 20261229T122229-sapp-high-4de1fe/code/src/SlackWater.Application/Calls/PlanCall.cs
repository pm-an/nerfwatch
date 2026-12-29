using FluentValidation;
using SlackWater.Application.Common;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string? Berth, DateTimeOffset? Arrival, int? ExpectedRevision);

internal sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator()
    {
        RuleFor(command => command.Berth).Text(100);
        RuleFor(command => command.Arrival).NotNull();
        RuleFor(command => command.ExpectedRevision).NotNull();
    }
}

public sealed class PlanCallHandler(IValidator<PlanCallCommand> validator, PlanWriter writer)
{
    public async Task<Result<CallResponse>> HandleAsync(PlanCallCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FailureOfAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var stay = new RequestedStay(command.CallId, command.Berth!, command.Arrival!.Value, command.ExpectedRevision!.Value);
        var saved = await writer.SaveAsync([stay], cancellationToken);

        return saved.Match<Result<CallResponse>>(calls => calls[0], failure => failure);
    }
}

using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record CreateCallCommand(
    string VesselName,
    decimal Length,
    decimal Draught,
    bool NeedsShorePower,
    DateTimeOffset RequestedArrival,
    int StayMinutes,
    int? Priority = null);

public sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).Text(100);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(30, 20160);
        RuleFor(command => command.Priority).InclusiveBetween(1, 5);
    }
}

public sealed class CreateCallHandler(ISlackWaterDb db, TimeProvider clock, IValidator<CreateCallCommand> validator)
    : ValidatingHandler<CreateCallCommand, CallResponse>(validator)
{
    protected override async Task<Result<CallResponse>> ExecuteAsync(CreateCallCommand command, CancellationToken cancellationToken)
    {
        var request = new CallRequest(
            command.VesselName,
            command.Length,
            command.Draught,
            command.NeedsShorePower,
            command.RequestedArrival,
            command.StayMinutes,
            command.Priority ?? 1);
        var call = ShipCall.Register(request, clock.GetUtcNow());
        db.Calls.Add(call);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

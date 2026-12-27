using FluentValidation;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record CreateCallCommand(
    string VesselName,
    decimal Length,
    decimal Draught,
    bool NeedsShorePower,
    DateTimeOffset RequestedArrival,
    int StayMinutes,
    int Priority = 1);

internal sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    private const int LongestName = 100;
    private const int ShortestStay = 30;
    private const int LongestStay = 20160;
    private const int HighestPriority = 5;

    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).Text(LongestName);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(ShortestStay, LongestStay);
        RuleFor(command => command.Priority).InclusiveBetween(1, HighestPriority);
    }
}

public sealed class CreateCallHandler(ISlackWaterDb db, IValidator<CreateCallCommand> validator, TimeProvider clock)
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Failure.Invalid(validation);
        }

        var call = new ShipCall
        {
            VesselName = command.VesselName,
            Length = command.Length,
            Draught = command.Draught,
            NeedsShorePower = command.NeedsShorePower,
            RequestedArrival = command.RequestedArrival,
            StayMinutes = command.StayMinutes,
            Priority = command.Priority,
        };
        db.Calls.Add(call);
        db.Record(call, CallEventKind.Created, clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

using FluentValidation;
using SlackWater.Application.Data;
using SlackWater.Application.Results;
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

public sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).StorableText(100);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(30, 20160);
        RuleFor(command => command.Priority).InclusiveBetween(1, 5);
    }
}

public sealed class CreateCallHandler(IValidator<CreateCallCommand> validator, IHarbourDb db, CallLog log)
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await validator.CheckAsync(command, cancellationToken) is { } failure)
        {
            return failure;
        }

        var call = new ShipCall
        {
            PublicId = Guid.NewGuid(),
            VesselName = command.VesselName,
            Length = command.Length,
            Draught = command.Draught,
            NeedsShorePower = command.NeedsShorePower,
            RequestedArrival = command.RequestedArrival,
            StayMinutes = command.StayMinutes,
            Priority = command.Priority,
        };
        db.Calls.Add(call);
        log.Record(call, CallEventKind.Created, call.VesselName);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

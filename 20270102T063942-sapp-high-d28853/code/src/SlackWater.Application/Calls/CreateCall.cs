using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record CreateCallCommand(
    string VesselName,
    decimal Length,
    decimal Draught,
    bool NeedsShorePower,
    DateTimeOffset RequestedArrival,
    int StayMinutes)
{
    public int Priority { get; init; } = 1;
}

public sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).NotEmpty().MaximumLength(100).Storable();
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(30, 20160);
        RuleFor(command => command.Priority).InclusiveBetween(1, 5);
    }
}

public sealed class CreateCallHandler(ISlackWaterDb db, ChangeLog changes, IValidator<CreateCallCommand> validator)
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await validator.FailureForAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var call = new ShipCall
        {
            PublicId = Guid.NewGuid(),
            VesselName = command.VesselName,
            Length = command.Length,
            Draught = command.Draught,
            NeedsShorePower = command.NeedsShorePower,
            RequestedArrival = command.RequestedArrival.ToUniversalTime(),
            Stay = TimeSpan.FromMinutes(command.StayMinutes),
            Priority = command.Priority,
        };
        db.Calls.Add(call);
        changes.Record(call, CallEventKind.Created, EventTexts.Requested(call.RequestedArrival));
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

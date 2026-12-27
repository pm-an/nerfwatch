using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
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
        RuleFor(command => command.VesselName).IsText(100);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(30, 20160);
        RuleFor(command => command.Priority).InclusiveBetween(1, 5);
    }
}

public sealed class CreateCallHandler(ISlackWaterDb db, CallJournal journal, IValidator<CreateCallCommand> validator)
{
    public async Task<Outcome<CallResponse>> HandleAsync(CreateCallCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FindErrorsAsync(command, cancellationToken) is { } invalid)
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
            RequestedArrival = command.RequestedArrival,
            StayMinutes = command.StayMinutes,
            Priority = command.Priority,
        };
        db.Calls.Add(call);
        journal.Record(call, CallEventKind.Created, EventDetails.Created(call));
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

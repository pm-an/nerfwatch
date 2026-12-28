using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record CreateCallCommand(
    string? VesselName,
    decimal? Length,
    decimal? Draught,
    bool? NeedsShorePower,
    DateTimeOffset? RequestedArrival,
    int? StayMinutes,
    int? Priority);

public sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).StoredText(100);
        RuleFor(command => command.Length).NotNull().GreaterThan(0);
        RuleFor(command => command.Draught).NotNull().GreaterThan(0);
        RuleFor(command => command.NeedsShorePower).NotNull();
        RuleFor(command => command.RequestedArrival).NotNull();
        RuleFor(command => command.StayMinutes).NotNull().InclusiveBetween(30, 20160);
        RuleFor(command => command.Priority).InclusiveBetween(1, 5);
    }
}

public sealed class CreateCallHandler(ISlackWaterDb db, CallJournal journal, IValidator<CreateCallCommand> validator)
{
    private const int DefaultPriority = 1;

    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand command, CancellationToken cancellationToken)
    {
        if (validator.Failure(command) is { } invalid)
        {
            return invalid;
        }

        var call = new ShipCall
        {
            PublicId = Guid.NewGuid(),
            VesselName = command.VesselName!,
            Length = command.Length!.Value,
            Draught = command.Draught!.Value,
            NeedsShorePower = command.NeedsShorePower!.Value,
            RequestedArrival = command.RequestedArrival!.Value,
            StayMinutes = command.StayMinutes!.Value,
            Priority = command.Priority ?? DefaultPriority,
        };
        db.Calls.Add(call);
        journal.Record(call, CallEventKind.Created, CallJournal.CreatedDetails);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

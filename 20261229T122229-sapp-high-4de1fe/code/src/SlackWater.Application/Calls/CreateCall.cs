using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.Data;

namespace SlackWater.Application.Calls;

public sealed record CreateCallCommand(
    string? VesselName,
    decimal? Length,
    decimal? Draught,
    bool? NeedsShorePower,
    DateTimeOffset? RequestedArrival,
    int? StayMinutes,
    int? Priority);

internal sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).Text(100);
        RuleFor(command => command.Length).NotNull().GreaterThan(0);
        RuleFor(command => command.Draught).NotNull().GreaterThan(0);
        RuleFor(command => command.NeedsShorePower).NotNull();
        RuleFor(command => command.RequestedArrival).NotNull();
        RuleFor(command => command.StayMinutes).NotNull().InclusiveBetween(30, 20160);
        RuleFor(command => command.Priority).InclusiveBetween(1, 5);
    }
}

public sealed class CreateCallHandler(IValidator<CreateCallCommand> validator, IHarbourStore store, CallJournal journal)
{
    private const int DefaultPriority = 1;

    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FailureOfAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var call = new CallEntity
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
        store.Calls.Add(call);
        journal.Record(call, CallEventKind.Created, EventDetails.Created(call.RequestedArrival));
        await store.SaveChangesAsync(cancellationToken);

        return CallResponse.From(call);
    }
}

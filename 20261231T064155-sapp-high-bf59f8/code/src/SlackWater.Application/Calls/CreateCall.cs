using FluentValidation;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Application.Results;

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
    private const int LongestName = 100;
    private const int ShortestStay = 30;
    private const int LongestStay = 20160;
    private const int LowestPriority = 1;
    private const int HighestPriority = 5;

    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).Text(LongestName);
        RuleFor(command => command.Length).NotNull().GreaterThan(0);
        RuleFor(command => command.Draught).NotNull().GreaterThan(0);
        RuleFor(command => command.NeedsShorePower).NotNull();
        RuleFor(command => command.RequestedArrival).NotNull();
        RuleFor(command => command.StayMinutes).NotNull().InclusiveBetween(ShortestStay, LongestStay);
        RuleFor(command => command.Priority).InclusiveBetween(LowestPriority, HighestPriority);
    }
}

public sealed class CreateCallHandler(IValidator<CreateCallCommand> validator, IHarbourDb db, CallHistory history)
{
    private const int DefaultPriority = 1;

    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FailureAsync(command, cancellationToken) is { } invalid)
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
        history.Record(call, CallEventKind.Created, EventTexts.Created);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

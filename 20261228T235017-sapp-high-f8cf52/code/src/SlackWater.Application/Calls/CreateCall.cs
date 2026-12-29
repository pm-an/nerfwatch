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
    int StayMinutes,
    int Priority = 1);

public sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    private const int LongestName = 100;
    private const int ShortestStay = 30;
    private const int LongestStay = 20160;

    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).PlainText(LongestName);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(ShortestStay, LongestStay);
        RuleFor(command => command.Priority).InclusiveBetween(1, 5);
    }
}

public sealed class CreateCallHandler(IHarbourDb db, ChangeRecorder recorder, IValidator<CreateCallCommand> validator)
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FailureAsync(command, cancellationToken) is { } invalid)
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
        recorder.Record(call, CallEventKind.Created, $"{call.VesselName} asks for {call.RequestedArrival:u}");
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.Persistence;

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
        RuleFor(command => command.VesselName).BoundedText(CallLimits.LongestName);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(CallLimits.ShortestStay, CallLimits.LongestStay);
        RuleFor(command => command.Priority).InclusiveBetween(CallLimits.LowestPriority, CallLimits.HighestPriority);
    }
}

public static class CallLimits
{
    public const int LongestName = 100;
    public const int ShortestStay = 30;
    public const int LongestStay = 20160;
    public const int LowestPriority = 1;
    public const int HighestPriority = 5;
}

public sealed class CreateCallHandler(IHarbourDbContext db, IValidator<CreateCallCommand> validator, CallRecorder recorder)
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Failures.Invalid(validation);
        }

        var call = new ShipCall
        {
            PublicId = Guid.NewGuid(),
            VesselName = command.VesselName,
            Length = command.Length,
            Draught = command.Draught,
            NeedsShorePower = command.NeedsShorePower,
            RequestedArrival = command.RequestedArrival.ToUniversalTime(),
            StayMinutes = command.StayMinutes,
            Priority = command.Priority ?? CallLimits.LowestPriority,
        };
        db.Calls.Add(call);
        recorder.Created(call);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(CallResponse.From(call));
    }
}

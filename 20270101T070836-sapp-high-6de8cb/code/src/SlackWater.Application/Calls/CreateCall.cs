using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain.Calls;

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
        RuleFor(command => command.VesselName).StorableText(100);
        RuleFor(command => command.Length).NotNull().GreaterThan(0);
        RuleFor(command => command.Draught).NotNull().GreaterThan(0);
        RuleFor(command => command.NeedsShorePower).NotNull();
        RuleFor(command => command.RequestedArrival).SupportedTime();
        RuleFor(command => command.StayMinutes).NotNull().InclusiveBetween(30, 20160);
        RuleFor(command => command.Priority).InclusiveBetween(1, 5);
    }
}

public sealed class CreateCallHandler(IHarbourDb db, IValidator<CreateCallCommand> validator, TimeProvider clock)
{
    private const int DefaultPriority = 1;

    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailure();
        }

        var call = new ShipCall
        {
            PublicId = Guid.NewGuid(),
            VesselName = command.VesselName!,
            Length = command.Length!.Value,
            Draught = command.Draught!.Value,
            NeedsShorePower = command.NeedsShorePower!.Value,
            RequestedArrival = command.RequestedArrival!.Value.ToStored(),
            StayMinutes = command.StayMinutes!.Value,
            Priority = command.Priority ?? DefaultPriority,
        };
        db.Calls.Add(call);
        db.RecordCreated(call, clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

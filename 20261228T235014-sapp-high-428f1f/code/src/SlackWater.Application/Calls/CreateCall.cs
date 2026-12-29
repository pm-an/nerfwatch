using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record CreateCallCommand(
    string VesselName,
    decimal Length,
    decimal Draught,
    bool NeedsShorePower,
    DateTimeOffset RequestedArrival,
    int StayMinutes,
    int Priority = ShipCall.DefaultPriority);

public sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    private const int LongestName = 100;
    private const int ShortestStay = 30;
    private const int LongestStay = 20160;
    private const int LowestPriority = 1;
    private const int HighestPriority = 5;

    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).StorableText(LongestName);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(ShortestStay, LongestStay);
        RuleFor(command => command.Priority).InclusiveBetween(LowestPriority, HighestPriority);
    }
}

public sealed class CreateCallHandler(ISlackWaterDb db, TimeProvider clock) : IHandler<CreateCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand command, CancellationToken cancellationToken)
    {
        var visit = new Visit(
            Guid.NewGuid(),
            command.Length,
            command.Draught,
            command.NeedsShorePower,
            command.RequestedArrival,
            TimeSpan.FromMinutes(command.StayMinutes));
        var call = ShipCall.Create(visit, command.VesselName, command.Priority, clock.GetUtcNow());
        db.Calls.Add(call);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

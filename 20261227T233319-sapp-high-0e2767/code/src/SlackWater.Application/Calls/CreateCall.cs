using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record CreateCallCommand(
    string VesselName,
    decimal Length,
    decimal Draught,
    bool NeedsShorePower,
    DateTimeOffset RequestedArrival,
    int StayMinutes,
    int Priority = CreateCallCommand.DefaultPriority)
{
    public const int DefaultPriority = 1;
}

internal sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    private const int LongestName = 100;
    private const int ShortestStay = 30;
    private const int LongestStay = 20160;
    private const int LowestPriority = 1;
    private const int HighestPriority = 5;

    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).Text(LongestName);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.RequestedArrival).SupportedTime();
        RuleFor(command => command.StayMinutes).InclusiveBetween(ShortestStay, LongestStay);
        RuleFor(command => command.Priority).InclusiveBetween(LowestPriority, HighestPriority);
    }
}

internal sealed class CreateCallHandler(ISlackWaterDb db, TimeProvider clock)
    : IRequestHandler<CreateCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand request, CancellationToken cancellationToken)
    {
        var visit = new Visit(
            Guid.CreateVersion7(clock.GetUtcNow()),
            request.Length,
            request.Draught,
            request.NeedsShorePower,
            request.RequestedArrival,
            TimeSpan.FromMinutes(request.StayMinutes));
        var call = new ShipCall(request.VesselName, visit, request.Priority, clock.GetUtcNow());
        db.Calls.Add(call);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.Of(call);
    }
}

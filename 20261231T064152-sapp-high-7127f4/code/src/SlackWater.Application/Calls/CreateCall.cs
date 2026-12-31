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
    int Priority = 1);

internal sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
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

internal sealed class CreateCallHandler(IHarbourDb db, TimeProvider time) : IHandler<CreateCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var visit = new Visit(
            Guid.CreateVersion7(now),
            request.Length,
            request.Draught,
            request.NeedsShorePower,
            request.RequestedArrival,
            TimeSpan.FromMinutes(request.StayMinutes));
        var call = ShipCall.Create(request.VesselName, visit, request.Priority, now);
        db.Calls.Add(call);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.Of(call);
    }
}

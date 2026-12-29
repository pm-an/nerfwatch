using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Domain.Calls;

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

internal sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    private const int LongestName = 100;
    private const int ShortestStayMinutes = 30;
    private const int LongestStayMinutes = 20160;
    private const int LowestPriority = 1;
    private const int HighestPriority = 5;

    public CreateCallValidator()
    {
        RuleFor(call => call.VesselName).IsText(LongestName);
        RuleFor(call => call.Length).GreaterThan(0);
        RuleFor(call => call.Draught).GreaterThan(0);
        RuleFor(call => call.StayMinutes).InclusiveBetween(ShortestStayMinutes, LongestStayMinutes);
        RuleFor(call => call.Priority).InclusiveBetween(LowestPriority, HighestPriority);
    }
}

internal sealed class CreateCallHandler(IHarbourDb db, TimeProvider clock) : IHandler<CreateCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand request, CancellationToken cancellationToken)
    {
        var (call, created) = ShipCall.Create(
            new NewCall(
                request.VesselName,
                request.Length,
                request.Draught,
                request.NeedsShorePower,
                request.RequestedArrival,
                TimeSpan.FromMinutes(request.StayMinutes),
                request.Priority),
            clock.GetUtcNow());
        db.Calls.Add(call);
        db.Record(created);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.Of(call);
    }
}

using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain.Calls;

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
    private const int ShortestStayMinutes = 30;
    private const int LongestStayMinutes = 20160;
    private const int LowestPriority = 1;
    private const int HighestPriority = 5;

    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).MustBeText(LongestName);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(ShortestStayMinutes, LongestStayMinutes);
        RuleFor(command => command.Priority).InclusiveBetween(LowestPriority, HighestPriority);
    }
}

internal sealed class CreateCallHandler(IHarbourDb db) : IHandler<CreateCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand request, CancellationToken cancellationToken)
    {
        var call = ShipCall.Register(
            request.VesselName,
            request.Length,
            request.Draught,
            request.NeedsShorePower,
            request.RequestedArrival,
            request.StayMinutes,
            request.Priority);
        db.Calls.Add(call);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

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
    int StayMinutes)
{
    public int Priority { get; init; } = CreateCallValidator.LowestPriority;
}

public sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    public const int MaximumNameLength = 100;
    public const int LowestPriority = 1;

    private const int ShortestStay = 30;
    private const int LongestStay = 20160;
    private const int HighestPriority = 5;

    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).IsText(MaximumNameLength);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(ShortestStay, LongestStay);
        RuleFor(command => command.Priority).InclusiveBetween(LowestPriority, HighestPriority);
    }
}

public sealed class CreateCallHandler(IHarbourDbContext db, IValidator<CreateCallCommand> validator, TimeProvider clock)
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand command, CancellationToken cancellationToken)
    {
        if (validator.FindProblems(command) is { } problems)
        {
            return problems;
        }

        var visit = new Visit(
            Guid.NewGuid(),
            command.Length,
            command.Draught,
            command.NeedsShorePower,
            command.RequestedArrival,
            TimeSpan.FromMinutes(command.StayMinutes));
        var call = new ShipCall(command.VesselName, visit, command.Priority, clock.GetUtcNow());
        db.Calls.Add(call);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}

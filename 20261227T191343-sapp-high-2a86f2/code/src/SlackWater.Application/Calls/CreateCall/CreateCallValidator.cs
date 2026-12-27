using FluentValidation;
using SlackWater.Application.Common;

namespace SlackWater.Application.Calls.CreateCall;

internal sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    private const int MostNameCharacters = 100;
    private const int ShortestStay = 30;
    private const int LongestStay = 20_160;
    private const int LowestPriority = 1;
    private const int HighestPriority = 5;

    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).HasCharacters(MostNameCharacters, ErrorTexts.VesselNameLength);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(ShortestStay, LongestStay);
        RuleFor(command => command.Priority).InclusiveBetween(LowestPriority, HighestPriority);
    }
}

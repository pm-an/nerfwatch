using FluentValidation;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

internal sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator(BerthRule knownBerth)
    {
        // JSON can hold a null in the list, whatever the type says.
        RuleFor(command => command.Stays)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(stays => stays.All(stay => stay is not null)).WithMessage(ErrorTexts.MissingStay)
            .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count).WithMessage(ErrorTexts.RepeatedCall);
        RuleForEach(command => command.Stays).ChildRules(stay =>
        {
            stay.RuleFor(value => value.Berth).MustAsync(knownBerth.ExistsAsync).WithMessage(ErrorTexts.UnknownBerth);
            stay.RuleFor(value => value.Arrival).SupportedTime();
        });
    }
}

internal sealed class SaveDayPlanHandler(StaySaver saver) : IRequestHandler<SaveDayPlanCommand, SaveDayPlanResponse>
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand request, CancellationToken cancellationToken)
    {
        var stays = request.Stays
            .Select(stay => new RequestedStay(stay.CallId, new Slot(stay.Berth, stay.Arrival), stay.ExpectedRevision))
            .ToList();
        var saved = await saver.SaveAsync(stays, cancellationToken);
        return saved.Match<Result<SaveDayPlanResponse>>(calls => new SaveDayPlanResponse(calls), failure => failure);
    }
}

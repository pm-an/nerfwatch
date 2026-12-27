using FluentValidation;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;

namespace SlackWater.Application.Planning;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

internal sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator(BerthCodes berths)
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleFor(command => command.Stays).NotEmpty();
        RuleForEach(command => command.Stays).NotNull();
        RuleFor(command => command.Stays)
            .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count)
            .WithMessage(InputTexts.SameCallTwice);
        RuleForEach(command => command.Stays).ChildRules(stay =>
            stay.RuleFor(value => value.Berth).MustAsync(berths.KnowsAsync).WithMessage(InputTexts.UnknownBerth));
    }
}

internal sealed class SaveDayPlanHandler(StaySaver saver) : IUseCase<SaveDayPlanCommand, SaveDayPlanResponse>
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand request, CancellationToken cancellationToken)
    {
        var saved = await saver.SaveAsync(request.Stays, cancellationToken);
        return saved.Map(calls => new SaveDayPlanResponse(calls));
    }
}

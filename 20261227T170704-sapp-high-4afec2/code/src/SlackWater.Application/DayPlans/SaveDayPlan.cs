using FluentValidation;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

internal sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator()
    {
        RuleFor(command => command.Stays).NotEmpty().WithMessage(ErrorTexts.StaysMissing);
        RuleForEach(command => command.Stays).NotNull().WithMessage(ErrorTexts.StayMissing);
        RuleFor(command => command.Stays)
            .Must(stays => stays.DistinctBy(stay => stay?.CallId).Count() == stays.Count)
            .WithMessage(ErrorTexts.CallTwice);
    }
}

internal sealed class SaveDayPlanHandler(StaySaver saver) : IRequestHandler<SaveDayPlanCommand, SaveDayPlanResponse>
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand request, CancellationToken cancellationToken)
    {
        var saved = await saver.SaveAsync(request.Stays, cancellationToken);
        return saved.Succeeded ? new SaveDayPlanResponse(saved.Value) : saved.Failure;
    }
}

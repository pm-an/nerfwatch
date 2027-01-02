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
        RuleFor(command => command.Stays).NotEmpty().WithMessage(InputErrors.NoStays);
        RuleForEach(command => command.Stays).NotNull();
        RuleFor(command => command.Stays)
            .Must(stays => stays.DistinctBy(stay => stay?.CallId).Count() == stays.Count)
            .WithMessage(InputErrors.CallTwice);
    }
}

internal sealed class SaveDayPlanHandler(StaySaver saver) : IHandler<SaveDayPlanCommand, SaveDayPlanResponse>
{
    public async Task<Outcome<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand request, CancellationToken cancellationToken)
    {
        var saved = await saver.SaveAsync(request.Stays, cancellationToken);
        return saved.IsSuccess ? new SaveDayPlanResponse(saved.Value) : saved.Failure;
    }
}

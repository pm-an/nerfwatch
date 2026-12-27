using FluentValidation;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

internal sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator(KnownBerths berths) => RuleFor(command => command.Stays)
        .Cascade(CascadeMode.Stop)
        .NotEmpty().WithMessage(ErrorTexts.NoStays)
        .Must(stays => stays.All(stay => stay is not null)).WithMessage(ErrorTexts.Required)
        .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count).WithMessage(ErrorTexts.CallTwice)
        .MustAsync(async (stays, cancellationToken) =>
        {
            var codes = await berths.CodesAsync(cancellationToken);
            return stays.All(stay => codes.Contains(stay.Berth));
        }).WithMessage(ErrorTexts.UnknownBerth);
}

internal sealed class SaveDayPlanHandler(StayKeeper stays) : IHandler<SaveDayPlanCommand, SaveDayPlanResponse>
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand request, CancellationToken cancellationToken)
    {
        var saved = await stays.SaveAsync(request.Stays, ErrorTexts.SomeCallNotFound, cancellationToken);
        return saved.Match<Result<SaveDayPlanResponse>>(calls => new SaveDayPlanResponse(calls), failure => failure);
    }
}

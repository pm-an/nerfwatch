using FluentValidation;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

internal sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator(IHarbourDb db)
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleFor(command => command.Stays).NotEmpty();
        RuleForEach(command => command.Stays).NotNull();
        RuleFor(command => command.Stays)
            .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count)
            .WithMessage(ErrorTexts.CallTwice);
        RuleFor(command => command.Stays)
            .MustAsync(async (stays, cancellationToken) =>
            {
                var codes = await KnownBerths.ReadCodesAsync(db, cancellationToken);
                return stays.All(stay => codes.Contains(stay.Berth));
            })
            .WithMessage(ErrorTexts.UnknownBerth);
    }
}

internal sealed class SaveDayPlanHandler(StayWriter writer) : IHandler<SaveDayPlanCommand, SaveDayPlanResponse>
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand request, CancellationToken cancellationToken)
    {
        var saved = await writer.SaveAsync(request.Stays, cancellationToken);
        return saved.Failure is { } failure ? failure : new SaveDayPlanResponse(saved.Value);
    }
}

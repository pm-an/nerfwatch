using FluentValidation;
using SlackWater.Application.Validation;

namespace SlackWater.Application.Board;

internal sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    private static readonly TimeSpan LongestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator() =>
        RuleFor(query => query.To)
            .GreaterThan(query => query.From).WithMessage(ErrorTexts.EndNotAfterStart)
            .Must((query, to) => to - query.From <= LongestPeriod).WithMessage(ErrorTexts.PeriodTooLong);
}

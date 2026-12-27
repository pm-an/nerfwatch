using FluentValidation;
using SlackWater.Application.Common;

namespace SlackWater.Application.Board;

internal sealed class GetBoardValidator : AbstractValidator<GetBoardQuery>
{
    private static readonly TimeSpan LongestPeriod = TimeSpan.FromDays(31);

    public GetBoardValidator()
    {
        RuleFor(query => query.From).NotNull().WithMessage(ErrorTexts.PeriodRequired);
        RuleFor(query => query.To).NotNull().WithMessage(ErrorTexts.PeriodRequired);
        RuleFor(query => query.To)
            .GreaterThan(query => query.From).WithMessage(ErrorTexts.StartBeforeEnd)
            .Must((query, to) => to - query.From <= LongestPeriod).WithMessage(ErrorTexts.PeriodTooLong)
            .When(query => query.From is not null && query.To is not null);
    }
}

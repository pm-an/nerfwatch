using FluentValidation.Results;

namespace SlackWater.Application.Common;

public static class ErrorTexts
{
    public const string InvalidInput = "The request is not valid.";
    public const string UnknownCall = "There is no call with this id.";
    public const string StaleCall = "The call was changed or cancelled by someone else.";
    public const string PlanBreaksRules = "The plan breaks harbour rules.";
    public const string UnknownBerth = "There is no berth with this code.";
    public const string UnstorableText = "The text contains characters that cannot be stored.";
    public const string EmptyStay = "A stay cannot be empty.";
    public const string RepeatedCall = "A call may appear only once.";
    public const string PeriodTooLong = "The period is at most 31 days.";
}

public static class Failures
{
    public static Failure NotFound() => new(FailureKind.NotFound, ErrorTexts.UnknownCall);

    public static Failure Conflict() => new(FailureKind.Conflict, ErrorTexts.StaleCall);

    public static Failure RuleBroken(IReadOnlyList<string> violations) =>
        new(FailureKind.RuleBroken, ErrorTexts.PlanBreaksRules) { Violations = violations };

    public static Failure Invalid(string field, string message) => new(FailureKind.Invalid, ErrorTexts.InvalidInput)
    {
        Fields = new Dictionary<string, string[]> { [field] = [message] },
    };

    public static Failure Invalid(ValidationResult validation) => new(FailureKind.Invalid, ErrorTexts.InvalidInput)
    {
        Fields = validation.ToDictionary(),
    };
}

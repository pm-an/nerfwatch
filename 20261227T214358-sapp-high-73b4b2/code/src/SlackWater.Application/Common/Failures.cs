using FluentValidation.Results;

namespace SlackWater.Application.Common;

internal static class Failures
{
    private const string InvalidInput = "The request is not valid.";
    private const string UnknownCall = "There is no such call.";
    private const string StaleRevision = "The call has changed or is cancelled.";
    private const string BrokenRules = "The plan breaks harbour rules.";

    public static readonly Failure CallNotFound = new(FailureKind.NotFound, UnknownCall);

    public static readonly Failure CallChanged = new(FailureKind.Conflict, StaleRevision);

    public static Failure Invalid(ValidationResult validation) =>
        new(FailureKind.Invalid, InvalidInput) { Fields = validation.ToDictionary().ToDictionary() };

    public static Failure Rules(IReadOnlyList<string> violations) =>
        new(FailureKind.RulesBroken, BrokenRules) { Violations = violations };
}

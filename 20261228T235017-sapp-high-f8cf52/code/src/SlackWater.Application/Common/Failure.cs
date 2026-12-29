namespace SlackWater.Application.Common;

public enum FailureKind
{
    Invalid,
    NotFound,
    Conflict,
    RulesBroken,
}

/// <summary>An expected way for a use case not to succeed.</summary>
public sealed record Failure(FailureKind Kind, string Detail)
{
    public IDictionary<string, string[]>? Errors { get; init; }

    public IReadOnlyList<string>? Violations { get; init; }

    public static Failure Invalid(IDictionary<string, string[]> errors) =>
        new(FailureKind.Invalid, Messages.InvalidInput) { Errors = errors };

    public static Failure UnknownCall() => new(FailureKind.NotFound, Messages.UnknownCall);

    public static Failure StaleCall() => new(FailureKind.Conflict, Messages.StaleCall);

    public static Failure RulesBroken(IReadOnlyList<string> violations) =>
        new(FailureKind.RulesBroken, Messages.RulesBroken) { Violations = violations };
}

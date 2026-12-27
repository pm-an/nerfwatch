namespace SlackWater.Application.Results;

public enum FailureKind
{
    Invalid,
    NotFound,
    Conflict,
    RulesBroken,
}

/// <summary>An expected way for a request to fail.</summary>
public sealed record Failure(FailureKind Kind, string Detail)
{
    public IDictionary<string, string[]> Errors { get; init; } = new Dictionary<string, string[]>();

    public IReadOnlyList<string> Violations { get; init; } = [];

    public static Failure Invalid(IDictionary<string, string[]> errors) =>
        new(FailureKind.Invalid, Messages.InvalidInput) { Errors = errors };

    public static Failure Invalid(string field, string message) =>
        Invalid(new Dictionary<string, string[]> { [field] = [message] });

    public static Failure NotFound() => new(FailureKind.NotFound, Messages.UnknownCall);

    public static Failure Conflict() => new(FailureKind.Conflict, Messages.StaleRevision);

    public static Failure RulesBroken(IReadOnlyList<string> violations) =>
        new(FailureKind.RulesBroken, Messages.PlanBreaksRules) { Violations = violations };
}

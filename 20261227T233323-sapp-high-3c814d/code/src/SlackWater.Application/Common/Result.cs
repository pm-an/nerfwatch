namespace SlackWater.Application.Common;

public enum FailureKind
{
    Invalid,
    NotFound,
    Conflict,
    BrokenRules,
}

public sealed record Failure(FailureKind Kind, string Message)
{
    public IDictionary<string, string[]> Errors { get; init; } = new Dictionary<string, string[]>();

    public IReadOnlyList<string> Violations { get; init; } = [];

    public static Failure Invalid(IDictionary<string, string[]> errors) => new(FailureKind.Invalid, ErrorTexts.Invalid) { Errors = errors };

    public static Failure Invalid(string field, string error) => Invalid(new Dictionary<string, string[]> { [field] = [error] });

    public static Failure NotFound() => new(FailureKind.NotFound, ErrorTexts.UnknownCall);

    public static Failure Conflict() => new(FailureKind.Conflict, ErrorTexts.StaleCall);

    public static Failure BrokenRules(IReadOnlyList<string> violations) =>
        new(FailureKind.BrokenRules, ErrorTexts.BrokenRules) { Violations = violations };
}

/// <summary>Either the value of a use case or the expected reason it did not happen.</summary>
public sealed class Result<T>
    where T : class
{
    private Result(T? value, Failure? failure)
    {
        Value = value;
        Failure = failure;
    }

    public T? Value { get; }

    public Failure? Failure { get; }

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Failure failure) => new(null, failure);
}

namespace SlackWater.Application.Results;

public enum FailureKind
{
    Invalid,
    NotFound,
    Conflict,
    RuleViolation,
}

public sealed record Failure(FailureKind Kind, string Message)
{
    public IDictionary<string, string[]> Errors { get; init; } = new Dictionary<string, string[]>();

    public IReadOnlyList<string> Violations { get; init; } = [];

    public static Failure NotFound() => new(FailureKind.NotFound, ErrorTexts.CallNotFound);

    public static Failure Conflict(string message) => new(FailureKind.Conflict, message);

    public static Failure Broken(IReadOnlyList<string> violations) =>
        new(FailureKind.RuleViolation, ErrorTexts.RulesBroken) { Violations = violations };
}

/// <summary>Either the answer of a use case or the expected reason why there is none.</summary>
public sealed class Result<T>
    where T : class
{
    public Result(T value) => Value = value;

    public Result(Failure failure) => Failure = failure;

    public T? Value { get; }

    public Failure? Failure { get; }

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(Failure failure) => new(failure);
}

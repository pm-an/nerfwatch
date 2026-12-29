namespace SlackWater.Application.Common;

public enum FailureKind
{
    Invalid,
    NotFound,
    Conflict,
    RulesBroken,
}

public sealed record Failure(
    FailureKind Kind,
    string Message,
    IReadOnlyDictionary<string, string[]>? Errors = null,
    IReadOnlyList<string>? Violations = null)
{
    public static Failure NotFound() => new(FailureKind.NotFound, Messages.UnknownCall);

    public static Failure Conflict(string message) => new(FailureKind.Conflict, message);

    public static Failure RulesBroken(IReadOnlyList<string> violations) =>
        new(FailureKind.RulesBroken, Messages.RulesBroken, Violations: violations);
}

public sealed class Result<T>
{
    private readonly T? _value;
    private readonly Failure? _failure;

    private Result(T? value, Failure? failure) => (_value, _failure) = (value, failure);

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Failure failure) => new(default, failure);

    public TAnswer Match<TAnswer>(Func<T, TAnswer> success, Func<Failure, TAnswer> failure) =>
        _failure is null ? success(_value!) : failure(_failure);
}

using FluentValidation.Results;

namespace SlackWater.Application.Common;

public enum FailureKind
{
    Invalid,
    NotFound,
    Conflict,
    BrokenRules,
}

/// <summary>An expected failure of a use case.</summary>
public sealed record Failure(FailureKind Kind, string Message)
{
    public IDictionary<string, string[]> Fields { get; private init; } = new Dictionary<string, string[]>();

    public IReadOnlyList<string> Violations { get; private init; } = [];

    public static Failure Invalid(ValidationResult validation) =>
        new(FailureKind.Invalid, ErrorMessages.InvalidInput) { Fields = validation.ToDictionary() };

    public static Failure NotFound() => new(FailureKind.NotFound, ErrorMessages.UnknownCall);

    public static Failure Conflict() => new(FailureKind.Conflict, ErrorMessages.StaleCall);

    public static Failure BrokenRules(IReadOnlyList<string> violations) =>
        new(FailureKind.BrokenRules, ErrorMessages.BrokenRules) { Violations = violations };
}

/// <summary>Either the answer of a use case or the reason there is none.</summary>
public sealed class Result<T>
    where T : class
{
    private readonly T? value;
    private readonly Failure? error;

    private Result(T? value, Failure? error)
    {
        this.value = value;
        this.error = error;
    }

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Failure error) => new(null, error);

    public TAnswer Match<TAnswer>(Func<T, TAnswer> success, Func<Failure, TAnswer> failure) =>
        value is not null ? success(value) : failure(error!);
}

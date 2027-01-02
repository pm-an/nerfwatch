namespace SlackWater.Application.Common;

public enum FailureKind
{
    Invalid,
    NotFound,
    Conflict,
    Rejected,
}

/// <summary>A failure that is part of normal use, such as a plan the water does not allow.</summary>
public sealed record Failure(FailureKind Kind, string Detail)
{
    public IReadOnlyList<string> Violations { get; init; } = [];

    public static Failure Invalid(string detail) => new(FailureKind.Invalid, detail);

    public static Failure NotFound(string detail) => new(FailureKind.NotFound, detail);

    public static Failure Conflict(string detail) => new(FailureKind.Conflict, detail);

    public static Failure Rejected(IReadOnlyList<string> violations) =>
        new(FailureKind.Rejected, ErrorTexts.PlanBreaksRules) { Violations = violations };
}

public sealed class Result<T>
    where T : class
{
    private readonly T? value;
    private readonly Failure? failure;

    private Result(T? value, Failure? failure)
    {
        this.value = value;
        this.failure = failure;
    }

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Failure failure) => new(null, failure);

    public TOut Match<TOut>(Func<T, TOut> succeeded, Func<Failure, TOut> failed)
    {
        ArgumentNullException.ThrowIfNull(succeeded);
        ArgumentNullException.ThrowIfNull(failed);
        return failure is null ? succeeded(value!) : failed(failure);
    }
}

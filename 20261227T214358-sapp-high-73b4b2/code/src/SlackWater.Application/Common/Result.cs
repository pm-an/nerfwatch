namespace SlackWater.Application.Common;

public enum FailureKind
{
    Invalid,
    NotFound,
    Conflict,
    RulesBroken,
}

public sealed record Failure(FailureKind Kind, string Detail)
{
    public IReadOnlyDictionary<string, string[]>? Fields { get; init; }

    public IReadOnlyList<string>? Violations { get; init; }
}

/// <summary>The value of a use case, or the expected reason why there is none.</summary>
public sealed class Result<T>
{
    private readonly T? value;
    private readonly Failure? failure;

    internal Result(T? value, Failure? failure)
    {
        this.value = value;
        this.failure = failure;
    }

    public static implicit operator Result<T>(Failure failure) => new(default, failure);

    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<Failure, TOut> onFailure) =>
        failure is null ? onSuccess(value!) : onFailure(failure);
}

public static class Result
{
    public static Result<T> Success<T>(T value) => new(value, null);
}

namespace SlackWater.Application.Common;

public enum FailureKind
{
    Invalid,
    NotFound,
    Conflict,
    RuleBroken,
}

public sealed record Failure(FailureKind Kind, string Message)
{
    /// <summary>The messages per input field of invalid input.</summary>
    public IDictionary<string, string[]> Fields { get; init; } = new Dictionary<string, string[]>();

    /// <summary>The codes of the broken harbour rules.</summary>
    public IReadOnlyList<string> Violations { get; init; } = [];
}

/// <summary>Either the value of a use case or the expected reason why there is none.</summary>
public sealed class Result<T>
{
    private Result(T? value, Failure? failure)
    {
        Value = value;
        Failure = failure;
    }

    public T? Value { get; }

    public Failure? Failure { get; }

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Failure failure) => new(default, failure);
}

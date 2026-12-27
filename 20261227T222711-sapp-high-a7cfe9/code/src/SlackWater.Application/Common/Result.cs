namespace SlackWater.Application.Common;

/// <summary>An expected way for a use case to fail.</summary>
public abstract record Failure
{
    public sealed record Invalid(IDictionary<string, string[]> Errors) : Failure;

    public sealed record NotFound(string Detail) : Failure;

    public sealed record Conflict(string Detail) : Failure;

    public sealed record Rejected(IReadOnlyList<string> Violations) : Failure;
}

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

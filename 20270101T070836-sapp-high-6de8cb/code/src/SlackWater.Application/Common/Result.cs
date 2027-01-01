namespace SlackWater.Application.Common;

public abstract record Failure;

public sealed record InvalidInput(IReadOnlyDictionary<string, string[]> Errors) : Failure
{
    public static InvalidInput For(string field, string error) =>
        new(new Dictionary<string, string[]> { [field] = [error] });
}

public sealed record Missing(string Detail) : Failure;

public sealed record Conflict(string Detail) : Failure;

public sealed record RulesBroken(IReadOnlyList<string> Violations) : Failure;

/// <summary>Either the value of a use case or the expected reason it failed.</summary>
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

namespace SlackWater.Application.Common;

public abstract record Result<T>
{
    public abstract TOut Match<TOut>(Func<T, TOut> onSuccess, Func<Failure, TOut> onFailure);

    public Result<TOut> Map<TOut>(Func<T, TOut> change) =>
        Match<Result<TOut>>(value => new Success<TOut>(change(value)), failure => new Failed<TOut>(failure));
}

public sealed record Success<T>(T Value) : Result<T>
{
    public override TOut Match<TOut>(Func<T, TOut> onSuccess, Func<Failure, TOut> onFailure) => onSuccess(Value);
}

public sealed record Failed<T>(Failure Failure) : Result<T>
{
    public override TOut Match<TOut>(Func<T, TOut> onSuccess, Func<Failure, TOut> onFailure) => onFailure(Failure);
}

public abstract record Failure;

public sealed record InvalidInput(IDictionary<string, string[]> Errors) : Failure;

public sealed record NotFound(string Detail) : Failure;

public sealed record Conflict(string Detail) : Failure;

public sealed record RulesBroken(IReadOnlyList<string> Violations) : Failure;

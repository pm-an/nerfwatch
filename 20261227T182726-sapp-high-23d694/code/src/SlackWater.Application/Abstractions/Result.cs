namespace SlackWater.Application.Abstractions;

/// <summary>Either the value that was asked for or the reason why there is none.</summary>
public sealed class Result<T>
{
    private readonly T? _value;
    private readonly Failure? _failure;

    private Result(T? value, Failure? failure)
    {
        _value = value;
        _failure = failure;
    }

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Failure failure) => new(default, failure);

    public TOut Match<TOut>(Func<T, TOut> onValue, Func<Failure, TOut> onFailure) =>
        _failure is null ? onValue(_value!) : onFailure(_failure);

    public Result<TOut> Map<TOut>(Func<T, TOut> map) => Match<Result<TOut>>(value => map(value), failure => failure);
}

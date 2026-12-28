namespace SlackWater.Application.Common;

/// <summary>What a request returns: a value, or the reason why there is none.</summary>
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
}

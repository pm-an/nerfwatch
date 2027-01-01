namespace SlackWater.Application.Common;

/// <summary>Either the answer to a request or the reason why it was refused.</summary>
public sealed class Result<T>
{
    private readonly T? _value;
    private readonly Failure? _failure;

    private Result(T? value, Failure? failure) => (_value, _failure) = (value, failure);

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Failure failure) => new(default, failure);

    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<Failure, TOut> onFailure) =>
        _failure is null ? onSuccess(_value!) : onFailure(_failure);
}

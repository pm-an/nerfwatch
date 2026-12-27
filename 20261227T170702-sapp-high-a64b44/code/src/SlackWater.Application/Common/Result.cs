namespace SlackWater.Application.Common;

/// <summary>The answer to a request, or the reason why there is none.</summary>
public sealed class Result<T>
    where T : class
{
    private readonly T? _value;
    private readonly Failure? _failure;

    private Result(T? value, Failure? failure)
    {
        _value = value;
        _failure = failure;
    }

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Failure failure) => new(null, failure);

    public TOut Match<TOut>(Func<T, TOut> onValue, Func<Failure, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onValue);
        ArgumentNullException.ThrowIfNull(onFailure);
        return _failure is null ? onValue(_value!) : onFailure(_failure);
    }
}

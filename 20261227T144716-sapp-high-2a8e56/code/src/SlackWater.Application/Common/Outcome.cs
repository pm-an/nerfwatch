namespace SlackWater.Application.Common;

/// <summary>Either the answer to a request or the reason there is none.</summary>
public sealed class Outcome<T>
{
    private readonly T? _value;
    private readonly Failure? _failure;

    private Outcome(T? value, Failure? failure) => (_value, _failure) = (value, failure);

    public static implicit operator Outcome<T>(T value) => new(value, null);

    public static implicit operator Outcome<T>(Failure failure) => new(default, failure);

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<Failure, TResult> onFailure) =>
        _failure is null ? onSuccess(_value!) : onFailure(_failure);

    public Outcome<TNext> Map<TNext>(Func<T, TNext> next) =>
        Match<Outcome<TNext>>(value => next(value), failure => failure);
}

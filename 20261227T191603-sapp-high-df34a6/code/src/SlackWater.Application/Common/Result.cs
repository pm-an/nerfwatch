namespace SlackWater.Application.Common;

/// <summary>Either the value or the reason why there is none.</summary>
public sealed class Result<T>
{
    private readonly T? value;
    private readonly Failure? failure;

    private Result(T? value, Failure? failure)
    {
        this.value = value;
        this.failure = failure;
    }

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Failure failure) => new(default, failure);

    public TOut Match<TOut>(Func<T, TOut> onValue, Func<Failure, TOut> onFailure) =>
        failure is null ? onValue(value!) : onFailure(failure);
}

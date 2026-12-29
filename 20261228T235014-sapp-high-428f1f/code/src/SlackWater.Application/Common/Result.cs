namespace SlackWater.Application.Common;

/// <summary>Either the answer to a request or the reason why it is refused.</summary>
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

    public TOut Match<TOut>(Func<T, TOut> succeeded, Func<Failure, TOut> failed) =>
        failure is null ? succeeded(value!) : failed(failure);
}

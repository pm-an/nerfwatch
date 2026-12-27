namespace SlackWater.Application.Common;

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

    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<Failure, TOut> onFailure) =>
        failure is null ? onSuccess(value!) : onFailure(failure);

    public Result<TOut> Map<TOut>(Func<T, TOut> map) => Match<Result<TOut>>(success => map(success), failed => failed);
}

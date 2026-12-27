namespace SlackWater.Application.Common;

/// <summary>Either the value of a request or the reason why there is none.</summary>
public sealed class Result<T>
{
    private readonly T? value;
    private readonly Failure? failure;

    private Result(T? value, Failure? failure) => (this.value, this.failure) = (value, failure);

    public bool IsSuccess => failure is null;

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Failure failure) => new(default, failure);

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<Failure, TResult> onFailure) =>
        failure is null ? onSuccess(value!) : onFailure(failure);
}

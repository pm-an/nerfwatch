namespace SlackWater.Application.Results;

public sealed class Result<T>
    where T : class
{
    private Result(T? value, Failure? failure) => (Value, Failure) = (value, failure);

    public T? Value { get; }

    public Failure? Failure { get; }

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Failure failure) => new(null, failure);

    public TOut Match<TOut>(Func<T, TOut> success, Func<Failure, TOut> failed)
    {
        ArgumentNullException.ThrowIfNull(success);
        ArgumentNullException.ThrowIfNull(failed);
        return Value is { } value ? success(value) : failed(Failure ?? throw new InvalidOperationException());
    }
}

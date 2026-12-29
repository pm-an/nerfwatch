namespace SlackWater.Application.Common;

public abstract record Result<T>
{
    private Result()
    {
    }

    public static implicit operator Result<T>(T value) => new Success(value);

    public static implicit operator Result<T>(Failure failure) => new Refused(failure);

    public sealed record Success(T Value) : Result<T>;

    public sealed record Refused(Failure Failure) : Result<T>;
}

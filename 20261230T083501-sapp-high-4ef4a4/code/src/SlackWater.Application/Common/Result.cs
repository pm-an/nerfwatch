using System.Diagnostics.CodeAnalysis;

namespace SlackWater.Application.Common;

public sealed class Result<T>
    where T : notnull
{
    private Result(T? value, Failure? failure)
    {
        Value = value;
        Failure = failure;
    }

    public T? Value { get; }

    public Failure? Failure { get; }

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Failure))]
    public bool Succeeded => Failure is null;

    [SuppressMessage("Usage", "CA2225", Justification = "The conversions only shorten the return statements of handlers.")]
    public static implicit operator Result<T>(T value) => new(value, null);

    [SuppressMessage("Usage", "CA2225", Justification = "The conversions only shorten the return statements of handlers.")]
    public static implicit operator Result<T>(Failure failure) => new(default, failure);
}

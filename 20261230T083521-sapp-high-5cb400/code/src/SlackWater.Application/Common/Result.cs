namespace SlackWater.Application.Common;

public enum FailureKind
{
    Invalid,
    NotFound,
    Conflict,
    Rejected,
}

/// <summary>An expected failure.</summary>
public sealed record Failure(FailureKind Kind, string Detail)
{
    public IDictionary<string, string[]> Fields { get; private init; } = new Dictionary<string, string[]>();

    public IReadOnlyList<string> Violations { get; private init; } = [];

    public static Failure Invalid(IDictionary<string, string[]> fields) => new(FailureKind.Invalid, ErrorTexts.Invalid) { Fields = fields };

    public static Failure NotFound() => new(FailureKind.NotFound, ErrorTexts.UnknownCall);

    public static Failure Conflict(string detail) => new(FailureKind.Conflict, detail);

    public static Failure Rejected(IReadOnlyList<string> violations) =>
        new(FailureKind.Rejected, ErrorTexts.Rejected) { Violations = violations };
}

public sealed class Result<T>
    where T : class
{
    private Result(T? value, Failure? failure)
    {
        Value = value;
        Failure = failure;
    }

    public T? Value { get; }

    public Failure? Failure { get; }

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Failure failure) => new(null, failure);
}

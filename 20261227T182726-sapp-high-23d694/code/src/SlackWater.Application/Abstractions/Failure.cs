namespace SlackWater.Application.Abstractions;

/// <summary>An expected reason why a request is not carried out.</summary>
public abstract record Failure
{
    private Failure()
    {
    }

    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : Failure;

    public sealed record NotFound : Failure;

    public sealed record Conflict : Failure;

    public sealed record RulesBroken(IReadOnlyList<string> Violations) : Failure;

    public sealed record Unavailable : Failure;
}

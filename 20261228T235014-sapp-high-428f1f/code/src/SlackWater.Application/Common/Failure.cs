namespace SlackWater.Application.Common;

/// <summary>An expected reason why a request is refused.</summary>
public abstract record Failure
{
    private Failure()
    {
    }

    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : Failure
    {
        public static Invalid For(string field, string error) => new(new Dictionary<string, string[]> { [field] = [error] });
    }

    public sealed record NotFound(string Reason) : Failure;

    public sealed record Conflict(string Reason) : Failure;

    public sealed record RulesBroken(IReadOnlyList<string> Codes) : Failure;
}

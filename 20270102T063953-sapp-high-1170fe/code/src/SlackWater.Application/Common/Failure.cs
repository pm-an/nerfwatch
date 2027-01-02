namespace SlackWater.Application.Common;

/// <summary>An expected reason why a request was not carried out.</summary>
public abstract record Failure
{
    public sealed record InvalidInput(IReadOnlyDictionary<string, string[]> Errors) : Failure
    {
        public InvalidInput(string field, string error)
            : this(new Dictionary<string, string[]> { [field] = [error] })
        {
        }
    }

    public sealed record NotFound : Failure;

    public sealed record Conflict : Failure;

    public sealed record BrokenRules(IReadOnlyList<string> Violations) : Failure;

    public sealed record Unavailable : Failure;
}

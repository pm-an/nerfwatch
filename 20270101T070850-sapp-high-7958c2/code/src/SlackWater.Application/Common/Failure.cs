namespace SlackWater.Application.Common;

/// <summary>Why a request was refused.</summary>
public abstract record Failure
{
    private Failure()
    {
    }

    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : Failure
    {
        public Invalid(string field, string error)
            : this(new Dictionary<string, string[]> { [field] = [error] })
        {
        }
    }

    public sealed record NotFound(string Detail) : Failure;

    public sealed record Conflict(string Detail) : Failure;

    public sealed record BrokenRules(IReadOnlyList<string> Violations) : Failure;

    public sealed record Unavailable(string Detail) : Failure;
}

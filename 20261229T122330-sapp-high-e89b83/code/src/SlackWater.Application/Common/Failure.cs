namespace SlackWater.Application.Common;

/// <summary>Why a request was refused. The API turns each kind into its own status.</summary>
public abstract record Failure
{
    private Failure()
    {
    }

    public sealed record InvalidInput(IReadOnlyDictionary<string, string[]> Errors) : Failure
    {
        public InvalidInput(string field, string error)
            : this(new Dictionary<string, string[]> { [field] = [error] })
        {
        }
    }

    public sealed record UnknownCall : Failure;

    public sealed record ChangedCall : Failure;

    public sealed record BrokenRules(IReadOnlyList<string> Violations) : Failure;
}

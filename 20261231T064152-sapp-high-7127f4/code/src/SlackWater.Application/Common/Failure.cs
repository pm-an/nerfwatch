namespace SlackWater.Application.Common;

public abstract record Failure
{
    private Failure()
    {
    }

    public sealed record InvalidInput(IReadOnlyDictionary<string, string[]> Errors) : Failure;

    public sealed record UnknownCall : Failure;

    public sealed record StaleRevision : Failure;

    public sealed record CancelledCall : Failure;

    public sealed record BrokenRules(IReadOnlyList<string> Codes) : Failure;
}

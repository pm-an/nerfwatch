namespace SlackWater.Application.Common;

/// <summary>Why a request was refused. These are the expected failures; anything else is an exception.</summary>
public abstract record Failure
{
    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : Failure;

    public sealed record NotFound(string Reason) : Failure;

    public sealed record Conflict(string Reason) : Failure;

    public sealed record BrokenRules(IReadOnlyList<string> Codes) : Failure;
}

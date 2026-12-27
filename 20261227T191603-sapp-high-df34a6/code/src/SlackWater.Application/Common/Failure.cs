namespace SlackWater.Application.Common;

/// <summary>An expected reason why a request was not carried out.</summary>
public abstract record Failure;

public sealed record InvalidInput(IReadOnlyDictionary<string, string[]> Errors) : Failure;

public sealed record NotFound(string Detail) : Failure;

public sealed record Conflict(string Detail) : Failure;

public sealed record RulesBroken(IReadOnlyList<string> Violations) : Failure;

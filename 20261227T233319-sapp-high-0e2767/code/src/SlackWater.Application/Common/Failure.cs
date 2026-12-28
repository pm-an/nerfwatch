namespace SlackWater.Application.Common;

/// <summary>An expected reason why a request is not carried out.</summary>
public abstract record Failure;

public sealed record InvalidInput(IReadOnlyDictionary<string, string[]> Errors) : Failure;

public sealed record UnknownCall : Failure;

public sealed record OutdatedCall : Failure;

public sealed record BrokenRules(IReadOnlyList<string> Violations) : Failure;

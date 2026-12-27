namespace SlackWater.Application.Common;

/// <summary>An expected reason why a request is not carried out.</summary>
public abstract record Failure;

public sealed record InvalidInput(IReadOnlyDictionary<string, string[]> Errors) : Failure;

public sealed record NotFound(string Message) : Failure;

public sealed record Conflict(string Message) : Failure;

public sealed record BrokenRules(IReadOnlyList<string> Violations) : Failure;

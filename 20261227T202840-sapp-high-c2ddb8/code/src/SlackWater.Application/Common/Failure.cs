namespace SlackWater.Application.Common;

/// <summary>Why a use case refused a request.</summary>
public abstract record Failure;

public sealed record InvalidInput(IReadOnlyDictionary<string, string[]> Errors) : Failure;

public sealed record UnknownCall : Failure;

public sealed record StaleRevision : Failure;

public sealed record CallIsCancelled : Failure;

public sealed record BrokenRules(IReadOnlyList<string> Codes) : Failure;

using FluentValidation.Results;

namespace SlackWater.Application.Common;

/// <summary>An expected reason why a request is not carried out.</summary>
public abstract record Failure
{
    private Failure()
    {
    }

    public sealed record Invalid(IReadOnlyList<ValidationFailure> Errors) : Failure;

    public sealed record UnknownCall : Failure;

    public sealed record Conflict : Failure;

    public sealed record RulesBroken(IReadOnlyList<string> Violations) : Failure;
}

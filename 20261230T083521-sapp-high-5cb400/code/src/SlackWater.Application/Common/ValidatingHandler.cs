using FluentValidation;

namespace SlackWater.Application.Common;

/// <summary>A use case with input: it is validated before anything else happens.</summary>
public abstract class ValidatingHandler<TRequest, TResponse>(IValidator<TRequest> validator)
    where TResponse : class
{
    public async Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        return validation.IsValid
            ? await ExecuteAsync(request, cancellationToken)
            : Failure.Invalid(validation.ToDictionary());
    }

    protected abstract Task<Result<TResponse>> ExecuteAsync(TRequest request, CancellationToken cancellationToken);
}

using FluentValidation;

namespace SlackWater.Application.Common;

/// <summary>A use case that only runs with valid input.</summary>
public abstract class ValidatedHandler<TRequest, TResponse>(IValidator<TRequest> validator)
{
    public async Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        return validation.IsValid
            ? await ExecuteAsync(request, cancellationToken)
            : new Failed<TResponse>(new InvalidInput(validation.ToDictionary()));
    }

    protected abstract Task<Result<TResponse>> ExecuteAsync(TRequest request, CancellationToken cancellationToken);
}

using FluentValidation;

namespace SlackWater.Application.Common;

/// <summary>Refuses invalid requests before they reach their handler.</summary>
internal sealed class ValidatingHandler<TRequest, TResponse>(IValidator<TRequest> validator, IHandler<TRequest, TResponse> handler)
    : IHandler<TRequest, TResponse>
    where TResponse : class
{
    public async Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        return validation.IsValid
            ? await handler.HandleAsync(request, cancellationToken)
            : new Failure.Invalid(validation.ToDictionary().AsReadOnly());
    }
}

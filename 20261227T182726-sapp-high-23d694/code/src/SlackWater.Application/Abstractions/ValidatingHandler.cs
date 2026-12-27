using FluentValidation;

namespace SlackWater.Application.Abstractions;

internal sealed class ValidatingHandler<TRequest, TResponse>(IValidator<TRequest> validator, IHandler<TRequest, TResponse> next)
    : IHandler<TRequest, TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        return validation.IsValid
            ? await next.HandleAsync(request, cancellationToken)
            : new Failure.Invalid(validation.ToDictionary().AsReadOnly());
    }
}

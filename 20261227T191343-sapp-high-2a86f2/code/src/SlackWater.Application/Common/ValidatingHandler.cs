using FluentValidation;

namespace SlackWater.Application.Common;

/// <summary>Refuses invalid input before the handler of the use case sees it.</summary>
internal sealed class ValidatingHandler<TRequest, TResponse>(IHandler<TRequest, TResponse> inner, IValidator<TRequest> validator)
    : IHandler<TRequest, TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        return validation.IsValid
            ? await inner.HandleAsync(request, cancellationToken)
            : new Failure.Invalid(validation.ToDictionary().AsReadOnly());
    }
}

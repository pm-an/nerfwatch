using System.Text.Json;
using FluentValidation;

namespace SlackWater.Application.Common;

/// <summary>Refuses a request that its validator does not accept, before the handler sees it.</summary>
internal sealed class ValidatingHandler<TRequest, TResponse>(IValidator<TRequest> validator, IHandler<TRequest, TResponse> inner)
    : IHandler<TRequest, TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        return validation.IsValid
            ? await inner.HandleAsync(request, cancellationToken)
            : new Failure.Invalid(validation.Errors
                .GroupBy(error => JsonNamingPolicy.CamelCase.ConvertName(error.PropertyName), error => error.ErrorMessage)
                .ToDictionary(group => group.Key, group => group.ToArray()));
    }
}

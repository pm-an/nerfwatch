using System.Text.Json;
using FluentValidation;

namespace SlackWater.Application.Common;

/// <summary>Runs the validators of a request before its handler sees it.</summary>
internal sealed class ValidatingHandler<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators,
    IHandler<TRequest, TResponse> handler) : IHandler<TRequest, TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        foreach (var validator in validators)
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return new Failure.InvalidInput(validation.ToDictionary()
                    .ToDictionary(error => JsonNamingPolicy.CamelCase.ConvertName(error.Key), error => error.Value));
            }
        }

        return await handler.HandleAsync(request, cancellationToken);
    }
}

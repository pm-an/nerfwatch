using System.Text.Json;
using FluentValidation;

namespace SlackWater.Application.Common;

/// <summary>Lets only valid requests through to the handler of a use case.</summary>
internal sealed class ValidatingHandler<TRequest, TResponse>(
    IValidator<TRequest> validator,
    IRequestHandler<TRequest, TResponse> inner) : IRequestHandler<TRequest, TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (validation.IsValid)
        {
            return await inner.HandleAsync(request, cancellationToken);
        }

        return new InvalidInput(validation.Errors
            .GroupBy(error => InCamelCase(error.PropertyName), error => error.ErrorMessage)
            .ToDictionary(errors => errors.Key, errors => errors.ToArray()));
    }

    private static string InCamelCase(string path) =>
        string.Join('.', path.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}

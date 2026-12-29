using FluentValidation;

namespace SlackWater.Application.Common;

/// <summary>Runs a request: first its validators, then its handler.</summary>
public sealed class UseCase<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators,
    IHandler<TRequest, TResponse> handler)
{
    public async Task<Result<TResponse>> RunAsync(TRequest request, CancellationToken cancellationToken)
    {
        foreach (var validator in validators)
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return new Failure.Invalid(validation.ToDictionary().AsReadOnly());
            }
        }

        return await handler.HandleAsync(request, cancellationToken);
    }
}

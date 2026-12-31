using FluentValidation;

namespace SlackWater.Application.Common;

/// <summary>Runs a handler for valid requests only.</summary>
public sealed class UseCase<TRequest, TResponse>(IHandler<TRequest, TResponse> handler, IEnumerable<IValidator<TRequest>> validators)
{
    public async Task<Result<TResponse>> RunAsync(TRequest request, CancellationToken cancellationToken)
    {
        foreach (var validator in validators)
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                return new Failure.InvalidInput(validation.ToDictionary().AsReadOnly());
            }
        }

        return await handler.HandleAsync(request, cancellationToken);
    }
}

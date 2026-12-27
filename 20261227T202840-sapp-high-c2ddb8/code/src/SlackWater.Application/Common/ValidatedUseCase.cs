using FluentValidation;

namespace SlackWater.Application.Common;

/// <summary>Runs the validators of a request before the use case sees it.</summary>
internal sealed class ValidatedUseCase<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators,
    IUseCase<TRequest, TResponse> inner) : IUseCase<TRequest, TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        foreach (var validator in validators)
        {
            var outcome = await validator.ValidateAsync(request, cancellationToken);
            if (!outcome.IsValid)
            {
                return new InvalidInput(outcome.ToDictionary().AsReadOnly());
            }
        }

        return await inner.HandleAsync(request, cancellationToken);
    }
}

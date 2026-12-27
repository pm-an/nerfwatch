using FluentValidation;

namespace SlackWater.Application.Common;

/// <summary>Lets only valid input through to the handler of the use case.</summary>
internal sealed class ValidatingHandler<TRequest, TResponse>(
    IValidator<TRequest> validator,
    IRequestHandler<TRequest, TResponse> next) : IRequestHandler<TRequest, TResponse>
    where TResponse : class
{
    public async Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        var outcome = await validator.ValidateAsync(request, cancellationToken);
        return outcome.IsValid
            ? await next.HandleAsync(request, cancellationToken)
            : new InvalidInput(outcome.ToDictionary().AsReadOnly());
    }
}

using FluentValidation;

namespace SlackWater.Application.Common;

/// <summary>Turns away invalid requests before they reach the handler.</summary>
internal sealed class ValidatingHandler<TRequest, TAnswer>(IValidator<TRequest> validator, IHandler<TRequest, TAnswer> next)
    : IHandler<TRequest, TAnswer>
    where TAnswer : class
{
    public async Task<Outcome<TAnswer>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(request, cancellationToken);
        return result.IsValid
            ? await next.HandleAsync(request, cancellationToken)
            : new Failure.InvalidInput(result.ToDictionary().AsReadOnly());
    }
}

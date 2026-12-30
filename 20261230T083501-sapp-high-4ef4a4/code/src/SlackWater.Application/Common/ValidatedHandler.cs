using FluentValidation;

namespace SlackWater.Application.Common;

/// <summary>Runs the validator of a use case before its handler.</summary>
internal sealed class ValidatedHandler<TRequest, TResponse, THandler>(IValidator<TRequest> validator, THandler handler)
    : IHandler<TRequest, TResponse>
    where TResponse : notnull
    where THandler : IHandler<TRequest, TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        return validation.IsValid
            ? await handler.HandleAsync(request, cancellationToken)
            : new Failure.Invalid(validation.ToDictionary().AsReadOnly());
    }
}

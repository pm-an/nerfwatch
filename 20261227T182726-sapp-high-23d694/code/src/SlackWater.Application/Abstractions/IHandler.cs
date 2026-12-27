namespace SlackWater.Application.Abstractions;

/// <summary>Carries out one use case. The registered handler checks the request with its validator first.</summary>
public interface IHandler<in TRequest, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken);
}

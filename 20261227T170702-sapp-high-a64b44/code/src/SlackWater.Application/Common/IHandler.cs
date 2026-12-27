namespace SlackWater.Application.Common;

/// <summary>Carries out one kind of command or query.</summary>
public interface IHandler<in TRequest, TResponse>
    where TResponse : class
{
    Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken);
}

namespace SlackWater.Application.Common;

/// <summary>Carries out one command or answers one query.</summary>
public interface IHandler<in TRequest, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken);
}

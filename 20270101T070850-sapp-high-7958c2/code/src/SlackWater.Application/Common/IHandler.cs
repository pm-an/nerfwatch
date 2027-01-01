namespace SlackWater.Application.Common;

/// <summary>Handles one command or query.</summary>
public interface IHandler<in TRequest, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken);
}

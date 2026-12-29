namespace SlackWater.Application.Common;

/// <summary>Handles one command or query whose input is already valid.</summary>
public interface IHandler<in TRequest, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken);
}

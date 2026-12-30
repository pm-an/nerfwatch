namespace SlackWater.Application.Common;

public interface IHandler<in TRequest, TResponse>
    where TResponse : notnull
{
    Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken);
}

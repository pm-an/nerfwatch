namespace SlackWater.Application.Common;

public interface IRequestHandler<in TRequest, TResponse>
    where TResponse : class
{
    Task<Result<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken);
}

namespace SlackWater.Application.Common;

/// <summary>Carries out one use case.</summary>
public interface IHandler<in TRequest, TAnswer>
    where TAnswer : class
{
    Task<Outcome<TAnswer>> HandleAsync(TRequest request, CancellationToken cancellationToken);
}

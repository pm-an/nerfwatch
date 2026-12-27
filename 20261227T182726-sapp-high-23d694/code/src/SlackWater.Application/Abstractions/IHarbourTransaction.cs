namespace SlackWater.Application.Abstractions;

public interface IHarbourTransaction : IAsyncDisposable
{
    /// <summary>Saves every change and ends the transaction.</summary>
    Task CommitAsync(CancellationToken cancellationToken);
}

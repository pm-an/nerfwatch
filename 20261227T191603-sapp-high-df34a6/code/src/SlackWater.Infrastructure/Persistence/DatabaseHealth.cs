namespace SlackWater.Infrastructure.Persistence;

public sealed class DatabaseHealth(HarbourDbContext db)
{
    public Task<bool> AnswersAsync(CancellationToken cancellationToken) => db.Database.CanConnectAsync(cancellationToken);
}

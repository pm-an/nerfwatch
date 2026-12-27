namespace SlackWater.Api.Tests;

public sealed class StartTests
{
    [Test]
    public async Task Starting_again_on_a_used_database_keeps_what_is_there()
    {
        await using var server = await TestServer.StartAsync();
        try
        {
            using var first = server.CreateClient();
            await server.RunSqlAsync("DELETE FROM berths WHERE code = 'C'");

            await using var restarted = server.WithWebHostBuilder(_ => { });
            using var second = restarted.CreateClient();

            Assert.That(await server.CountAsync("berths"), Is.EqualTo(2));
            Assert.That(await server.CountAsync("tide_points"), Is.EqualTo(13));
        }
        finally
        {
            await server.DeleteDatabaseAsync();
        }
    }
}

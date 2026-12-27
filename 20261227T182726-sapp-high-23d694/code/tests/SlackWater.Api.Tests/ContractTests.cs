using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class ContractTests : HarbourFixture
{
    [Test]
    public async Task The_api_is_the_one_the_board_was_written_for()
    {
        var expected = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(RepositoryRoot(), "web", "openapi.json")))!;

        var actual = await GetAsync("/openapi/v1.json");

        Assert.Multiple(() =>
        {
            Assert.That(JsonNode.DeepEquals(actual["paths"], expected["paths"]), Is.True, actual["paths"]!.ToJsonString());
            Assert.That(JsonNode.DeepEquals(actual["components"], expected["components"]), Is.True, actual["components"]!.ToJsonString());
        });
    }

    [Test]
    public async Task Health_answers_without_a_body()
    {
        using var response = await Client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.That((response.StatusCode, response.Content.Headers.ContentLength), Is.EqualTo((HttpStatusCode.OK, (long?)0)));
    }

    [Test]
    public async Task Without_its_database_the_api_is_not_healthy()
    {
        await using var harbour = new TestHarbour();
        using var client = harbour.CreateClient();
        await harbour.QueryAsync(db => db.Database.EnsureDeletedAsync());

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "SlackWater.slnx")))
        {
            directory = directory.Parent ?? throw new InvalidOperationException("The tests run outside the repository.");
        }

        return directory.FullName;
    }
}

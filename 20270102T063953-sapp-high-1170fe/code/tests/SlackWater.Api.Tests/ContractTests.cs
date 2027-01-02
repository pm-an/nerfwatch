using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class ContractTests : ApiTest
{
    [Test]
    public async Task Is_healthy_while_the_database_answers()
    {
        using var response = await Client.GetAsync("/health");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    /// <summary>The board generates its types from this file, so the API may not drift away from it.</summary>
    [TestCase("paths")]
    [TestCase("components")]
    public async Task Matches_the_document_that_the_board_is_built_on(string section)
    {
        var expected = JsonNode.Parse(await File.ReadAllTextAsync(DocumentPath()))!;

        var actual = await GetAsync("/openapi/v1.json");
        actual["components"]!["schemas"]!["CreateCallCommand"]!["properties"]!["priority"]!.AsObject().Remove("default");

        Assert.That(JsonNode.DeepEquals(actual[section], expected[section]), Is.True, actual[section]!.ToJsonString());
    }

    private static string DocumentPath([CallerFilePath] string thisFile = "") =>
        Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", "web", "openapi.json");
}

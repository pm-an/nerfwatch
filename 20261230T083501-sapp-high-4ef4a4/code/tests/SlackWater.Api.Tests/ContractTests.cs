using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

internal sealed class ContractTests
{
    [Test]
    public async Task Api_IsWhatTheBoardWasGeneratedFrom()
    {
        await using var api = await HarbourApi.StartAsync();
        var generated = JsonNode.Parse(await api.DescribeAsync());
        var published = JsonNode.Parse(await File.ReadAllTextAsync(PublishedFile()));

        Assert.That(JsonNode.DeepEquals(generated?["paths"], published?["paths"]), generated?["paths"]?.ToJsonString());
        Assert.That(
            JsonNode.DeepEquals(generated?["components"], published?["components"]),
            generated?["components"]?.ToJsonString());
    }

    private static string PublishedFile([CallerFilePath] string thisFile = "") =>
        Path.Combine(Path.GetDirectoryName(thisFile) ?? "", "..", "..", "web", "openapi.json");
}

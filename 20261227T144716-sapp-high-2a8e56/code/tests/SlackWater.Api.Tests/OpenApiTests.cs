using System.Text.Json.Nodes;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class OpenApiTests : ApiFixture
{
    /// <summary>The web client is generated from the file, so the API must describe itself the same way.</summary>
    [TestCase("paths")]
    [TestCase("components")]
    public async Task The_api_matches_the_contract_of_the_web_client(string section)
    {
        var expected = JsonNode.Parse(await File.ReadAllTextAsync(FindContract()))![section];

        var actual = JsonNode.Parse(await Api.Client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative)))![section];

        Assert.That(JsonNode.DeepEquals(actual, expected), Is.True, actual?.ToJsonString());
    }

    private static string FindContract()
    {
        var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "SlackWater.slnx")))
        {
            folder = folder.Parent ?? throw new InvalidOperationException("The solution folder was not found.");
        }

        return Path.Combine(folder.FullName, "web", "openapi.json");
    }
}

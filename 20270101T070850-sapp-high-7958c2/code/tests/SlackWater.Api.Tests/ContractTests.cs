using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public class ContractTests : ApiTest
{
    [TestCase("paths")]
    [TestCase("components")]
    public async Task Api_describes_itself_as_the_board_expects(string part)
    {
        var expected = JsonNode.Parse(await File.ReadAllTextAsync(BoardContract()))![part]!;
        var actual = JsonNode.Parse(await Client.GetStringAsync("/openapi/v1.json"))![part]!;

        Assert.That(JsonNode.DeepEquals(actual, expected), actual.ToJsonString());
    }

    private static string BoardContract([CallerFilePath] string thisFile = "") =>
        Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", "web", "openapi.json");
}

using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class ContractTests : ApiTest
{
    [Test]
    public async Task The_API_describes_itself_as_in_the_contract_of_the_board()
    {
        var contract = JsonNode.Parse(await File.ReadAllTextAsync(ContractPath()))!;
        var actual = await GetAsync("/openapi/v1.json");
        Assert.That(TakeTags(actual), Is.EquivalentTo(TakeTags(contract)));
        Assert.That(JsonNode.DeepEquals(actual, contract), Is.True, actual.ToJsonString());
    }

    // The order of the tags has no meaning, so they are compared apart from the rest.
    private static string[] TakeTags(JsonNode document)
    {
        var tags = document["tags"]!.AsArray().Select(tag => Text(tag!, "name")).ToArray();
        document.AsObject().Remove("tags");
        return tags;
    }

    private static string ContractPath()
    {
        var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "SlackWater.slnx")))
        {
            folder = folder.Parent;
        }

        return Path.Combine(folder?.FullName ?? throw new InvalidOperationException("The solution was not found."), "web", "openapi.json");
    }
}

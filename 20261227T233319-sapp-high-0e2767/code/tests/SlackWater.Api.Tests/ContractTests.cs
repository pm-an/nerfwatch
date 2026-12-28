using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class ContractTests : ApiTests
{
    [Test]
    public async Task The_api_is_the_one_that_the_board_is_built_for()
    {
        var actual = JsonNode.Parse(await Client.GetStringAsync("/openapi/v1.json"))!;
        var expected = JsonNode.Parse(await File.ReadAllTextAsync(FindInRepository("web/openapi.json")))!;

        // The API also tells the default priority, which the file of the board leaves out.
        actual["components"]!["schemas"]!["CreateCallCommand"]!["properties"]!["priority"]!.AsObject().Remove("default");

        Assert.That(JsonNode.DeepEquals(actual["paths"], expected["paths"]), Is.True, actual["paths"]!.ToJsonString());
        Assert.That(JsonNode.DeepEquals(actual["components"], expected["components"]), Is.True, actual["components"]!.ToJsonString());
    }

    [Test]
    public async Task Health_is_good_while_the_database_answers() =>
        Assert.That((await Client.GetAsync("/health")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

    [TestCase("GET", "/nowhere", null, null, HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/not-an-id/history", null, null, HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/board", null, null, HttpStatusCode.MethodNotAllowed)]
    [TestCase("POST", "/api/calls", "not json", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("POST", "/api/calls", "", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("POST", "/api/calls", "[]", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("POST", "/api/calls", "{\"vesselName\":\"\\ud800\"}", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("POST", "/api/calls", "{}", "application/json; charset=unknown", HttpStatusCode.UnsupportedMediaType)]
    [TestCase("POST", "/api/calls", "<call/>", "application/xml", HttpStatusCode.UnsupportedMediaType)]
    public async Task Every_refusal_is_a_problem_document(
        string method,
        string address,
        string? body,
        string? contentType,
        HttpStatusCode expected)
    {
        foreach (var accept in new[] { "application/json", "text/html", "application/xml" })
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), address);
            request.Headers.Accept.ParseAdd(accept);
            if (body is not null)
            {
                request.Content = new ByteArrayContent(Encoding.UTF8.GetBytes(body));
                request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType!);
            }

            await ReadProblemAsync(await Client.SendAsync(request), expected);
        }
    }

    private static string FindInRepository(string path)
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var file = Path.Combine(folder.FullName, path);
            if (File.Exists(file))
            {
                return file;
            }
        }

        throw new FileNotFoundException("The file is not in a folder above the tests.", path);
    }
}

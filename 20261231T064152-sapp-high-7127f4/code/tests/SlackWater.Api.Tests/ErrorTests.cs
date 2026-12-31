using System.Net;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class ErrorTests : ApiTest
{
    [TestCase("GET", "/nowhere", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/42/suggestion", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/calls", HttpStatusCode.MethodNotAllowed)]
    [TestCase("POST", "/api/day-plan", HttpStatusCode.MethodNotAllowed)]
    public async Task Unknown_addresses_and_wrong_methods_get_a_problem_document(string method, string address, HttpStatusCode expected) =>
        await AssertProblemAsync(await Client.SendAsync(new HttpRequestMessage(new HttpMethod(method), address)), expected);

    [Test]
    public async Task A_client_that_wants_plain_text_still_gets_a_problem_document()
    {
        Client.DefaultRequestHeaders.Add("Accept", "text/plain");

        await AssertProblemAsync(await Client.GetAsync("/nowhere"), HttpStatusCode.NotFound);
        await AssertProblemAsync(await Client.GetAsync("/api/board"), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await SendAsync(HttpMethod.Post, "/api/calls", "{"), HttpStatusCode.BadRequest);
    }

    [TestCase("", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("not json", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("name=Vega", "application/x-www-form-urlencoded", HttpStatusCode.UnsupportedMediaType)]
    public async Task A_body_that_is_not_json_gets_a_problem_document(string body, string mediaType, HttpStatusCode expected) =>
        await AssertProblemAsync(await SendAsync(HttpMethod.Post, "/api/calls", body, mediaType), expected);

    [Test]
    public async Task The_database_answers_the_health_check() =>
        Assert.That((await Client.GetAsync("/health")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

    [Test]
    public async Task A_defect_of_the_server_gets_a_problem_document_too()
    {
        await Host.QueryAsync<object>("ALTER TABLE harbour_rules RENAME TO lost_rules; SELECT 1");

        await AssertProblemAsync(await Client.GetAsync(BoardPeriod), HttpStatusCode.InternalServerError);
    }

    [Test]
    public async Task The_api_is_what_the_contract_says()
    {
        var contract = await ReadContractAsync();
        var actual = await GetAsync("/openapi/v1.json");

        // The contract leaves out the default that api.md gives in words.
        actual["components"]!["schemas"]!["CreateCallCommand"]!["properties"]!["priority"]!.AsObject().Remove("default");
        Assert.Multiple(() =>
        {
            foreach (var part in List("paths", "components"))
            {
                Assert.That(JsonNode.DeepEquals(actual[part], contract[part]), Is.True, actual[part]!.ToJsonString());
            }
        });
    }

    private static async Task<JsonNode> ReadContractAsync()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "SlackWater.slnx")))
        {
            folder = folder.Parent ?? throw new InvalidOperationException("The solution folder was not found.");
        }

        return JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(folder.FullName, "web", "openapi.json")))!;
    }
}

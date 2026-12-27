using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

internal sealed class UnusualRequestTests : ApiTest
{
    [TestCase("GET", "/api/nothing", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/12/history", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/00000000-0000-0000-0000-000000000001/history", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/00000000-0000-0000-0000-000000000001/suggestion", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/board", HttpStatusCode.MethodNotAllowed)]
    [TestCase("GET", "/api/closures", HttpStatusCode.MethodNotAllowed)]
    [TestCase("POST", "/api/calls", HttpStatusCode.UnsupportedMediaType)]
    public async Task Every_error_is_a_problem_document(string method, string path, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Add("Accept", "text/html");

        var problem = await ReadAsync(await Client.SendAsync(request), expected);

        Assert.That((int)problem["status"]!, Is.EqualTo((int)expected));
    }

    [TestCase("{")]
    [TestCase("")]
    [TestCase("null")]
    [TestCase("[]")]
    [TestCase("\"text\"")]
    [TestCase("{\"stays\":null}")]
    public async Task A_body_of_another_shape_is_invalid(string json)
    {
        foreach (var (method, path) in new[] { (HttpMethod.Post, "/api/calls"), (HttpMethod.Post, "/api/closures"), (HttpMethod.Put, "/api/day-plan") })
        {
            using var request = new HttpRequestMessage(method, path) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
            await ReadAsync(await Client.SendAsync(request), HttpStatusCode.BadRequest);
        }
    }

    [Test]
    public async Task Extreme_calls_and_closures_do_not_stop_the_others()
    {
        var normal = await CreateAsync(NewCall());
        var extremes = new List<JsonNode>
        {
            await CreateAsync(NewCall("Last", "9999-12-31T23:59:59.9999999Z", 20160)),
            await CreateAsync(NewCall("First", "0001-01-01T00:00:00Z", 20160)),
        };
        foreach (var field in new[] { "length", "draught" })
        {
            var huge = NewCall($"Huge {field}");
            huge[field] = decimal.MaxValue;
            extremes.Add(await CreateAsync(huge));
        }

        await ReadAsync(
            await Client.PostAsJsonAsync("/api/closures", new JsonObject { ["from"] = "9000-01-01T00:00:00Z", ["to"] = "9999-12-31T23:59:59.9999999Z", ["reason"] = "End" }),
            HttpStatusCode.Created);

        foreach (var call in extremes)
        {
            await ReadAsync(await Client.GetAsync($"/api/calls/{call["id"]}/suggestion"));
            foreach (var arrival in new[] { "0001-01-01T00:00:00Z", "9999-12-31T23:59:59.9999999Z" })
            {
                await ReadAsync(await PutPlanAsync(call, "A", arrival), HttpStatusCode.UnprocessableEntity);
            }
        }

        var proposal = await ReadAsync(await Client.GetAsync("/api/day-plan"));
        Assert.That(proposal["stays"]!.AsArray().Select(stay => (string)stay!["callId"]!), Is.EqualTo(new[] { (string)normal["id"]! }));
        await BoardAsync("0001-01-01T00:00:00Z", "0001-01-03T00:00:00Z");
        await BoardAsync("9999-12-30T00:00:00Z", "9999-12-31T23:59:59.9999999Z");
    }

    [Test]
    public async Task Health_answers_while_the_database_does() =>
        Assert.That((await Client.GetAsync("/health")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

    [Test]
    public async Task The_api_describes_itself_as_agreed()
    {
        var agreed = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "openapi.json")))!;
        var actual = await ReadAsync(await Client.GetAsync("/openapi/v1.json"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(JsonNode.DeepEquals(actual["paths"], agreed["paths"]), Is.True, actual["paths"]!.ToJsonString());
            Assert.That(JsonNode.DeepEquals(actual["components"], agreed["components"]), Is.True, actual["components"]!.ToJsonString());
        }
    }
}

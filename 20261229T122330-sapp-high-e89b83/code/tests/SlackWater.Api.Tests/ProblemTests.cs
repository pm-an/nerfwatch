using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using static SlackWater.Api.Tests.HarbourApi;

namespace SlackWater.Api.Tests;

public sealed class ProblemTests : ApiTest
{
    [TestCase("GET", "/nowhere", null, HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/not-an-id/history", null, HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/calls", null, HttpStatusCode.MethodNotAllowed)]
    [TestCase("POST", "/api/calls", "{", HttpStatusCode.BadRequest)]
    [TestCase("POST", "/api/calls", "", HttpStatusCode.BadRequest)]
    [TestCase("POST", "/api/calls", "null", HttpStatusCode.BadRequest)]
    [TestCase("POST", "/api/calls", "[]", HttpStatusCode.BadRequest)]
    [TestCase("POST", "/api/closures", """{"from":"2027-03-01","to":"2027-03-02","reason":"\ud800"}""", HttpStatusCode.BadRequest)]
    [TestCase("PUT", "/api/day-plan", """{"stays":null}""", HttpStatusCode.BadRequest)]
    public async Task Every_failure_is_a_problem_document(string method, string address, string? json, HttpStatusCode expected) =>
        await ReadProblemAsync(await Api.SendAsync(new HttpMethod(method), address, json), expected);

    [TestCase("text/plain", HttpStatusCode.UnsupportedMediaType)]
    [TestCase("application/json; charset=utf-16", HttpStatusCode.BadRequest)]
    public async Task A_body_that_is_not_what_it_claims_is_a_problem_document(string contentType, HttpStatusCode expected)
    {
        using var body = new ByteArrayContent("{}}"u8.ToArray());
        body.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);

        await ReadProblemAsync(await Api.Client.PostAsync("/api/calls", body), expected);
    }

    [TestCase("/nowhere", HttpStatusCode.NotFound)]
    [TestCase("/api/board", HttpStatusCode.BadRequest)]
    public async Task A_client_that_accepts_only_HTML_still_gets_a_problem_document(string address, HttpStatusCode expected)
    {
        Api.Client.DefaultRequestHeaders.Add("Accept", "text/html");

        await ReadProblemAsync(await Api.Client.GetAsync(address), expected);
    }

    [Test]
    public async Task The_API_has_the_shape_the_board_was_generated_from()
    {
        await using var development = Api.WithWebHostBuilder(host => host.UseEnvironment("Development"));
        using var client = development.CreateClient();

        var actual = await ReadAsync(await client.GetAsync("/openapi/v1.json"));
        var agreed = JsonDocument.Parse(await File.ReadAllTextAsync(ContractPath())).RootElement;

        Assert.That(JsonElement.DeepEquals(actual.GetProperty("components"), agreed.GetProperty("components")), Is.True, actual.GetProperty("components").ToString());
        Assert.That(JsonElement.DeepEquals(actual.GetProperty("paths"), agreed.GetProperty("paths")), Is.True, actual.GetProperty("paths").ToString());
    }

    private static string ContractPath()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "SlackWater.slnx")))
        {
            folder = folder.Parent ?? throw new InvalidOperationException("The tests do not run inside the repository.");
        }

        return Path.Combine(folder.FullName, "web", "openapi.json");
    }
}

using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class HttpTests : ApiTest
{
    [Test]
    public async Task Health_is_good_while_the_database_answers()
    {
        var response = await Api.Client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Health_is_bad_when_the_database_is_gone()
    {
        await Api.Database.DisposeAsync();

        await HarbourApi.ReadProblemAsync(await Api.Client.GetAsync(new Uri("/health", UriKind.Relative)), 503);
    }

    [TestCase("GET", "/nowhere", 404)]
    [TestCase("GET", "/api/calls/not-an-id/history", 404)]
    [TestCase("DELETE", "/api/board", 405)]
    [TestCase("GET", "/api/calls", 405)]
    public async Task Wrong_addresses_and_methods_get_a_problem_document(string method, string address, int status)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri(address, UriKind.Relative));
        request.Headers.Add("Accept", "text/html");

        await HarbourApi.ReadProblemAsync(await Api.Client.SendAsync(request), status);
    }

    [TestCase("nonsense", "application/json", 400)]
    [TestCase("", "application/json", 400)]
    [TestCase("null", "application/json", 400)]
    [TestCase("[]", "application/json", 400)]
    [TestCase("from=1", "application/x-www-form-urlencoded", 415)]
    public async Task Bodies_that_are_not_json_get_a_problem_document(string body, string type, int status)
    {
        foreach (var address in new[] { "/api/calls", "/api/closures" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(address, UriKind.Relative))
            {
                Content = new StringContent(body, Encoding.UTF8, type),
            };
            request.Headers.Add("Accept", "application/json");

            await HarbourApi.ReadProblemAsync(await Api.Client.SendAsync(request), status);
        }
    }

    [Test]
    public async Task Api_matches_the_published_contract()
    {
        var served = JsonNode.Parse(await Api.Client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative)))!.AsObject();
        var published = JsonNode.Parse(await File.ReadAllTextAsync(PublishedContract()))!.AsObject();

        // The published contract names no default for the priority; api.md does.
        served["components"]!["schemas"]!["CreateCallCommand"]!["properties"]!["priority"]!.AsObject().Remove("default");
        Assert.That(JsonNode.DeepEquals(served["paths"], published["paths"]), Is.True, served["paths"]!.ToJsonString());
        Assert.That(JsonNode.DeepEquals(served["components"], published["components"]), Is.True, served["components"]!.ToJsonString());
    }

    private static string PublishedContract()
    {
        const string contract = "web/openapi.json";
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var candidate = Path.Combine(folder.FullName, contract);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException("The published contract is missing.", contract);
    }
}

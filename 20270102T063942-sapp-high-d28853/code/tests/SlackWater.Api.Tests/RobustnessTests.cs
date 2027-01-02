using System.Text.Json.Nodes;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class RobustnessTests : ApiTest
{
    private const string Call =
        """{"vesselName":"X","length":10,"draught":1,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""";

    [TestCase("POST", "/api/calls", "not json", 400)]
    [TestCase("POST", "/api/calls", "null", 400)]
    [TestCase("POST", "/api/calls", "{}", 400)]
    [TestCase("POST", "/api/closures", """{"from":"2027-03-02T00:00:00Z","to":"2027-03-01T00:00:00Z","reason":"x"}""", 400)]
    [TestCase("POST", "/api/closures", """{"from":"2027-03-01T00:00:00Z","to":"2027-03-02T00:00:00Z","reason":"a\u0000b"}""", 400)]
    [TestCase("POST", "/api/closures", """{"from":"2027-03-01T00:00:00Z","to":"2027-03-02T00:00:00Z","reason":"\ud800"}""", 400)]
    [TestCase("PUT", "/api/day-plan", """{"stays":null}""", 400)]
    [TestCase("GET", "/api/board", "", 400)]
    [TestCase("GET", "/api/board?from=2027-03-01T00:00:00Z&to=2027-04-02T00:00:00Z", "", 400)]
    [TestCase("GET", "/api/board?from=yesterday&to=2027-03-02T00:00:00Z", "", 400)]
    [TestCase("GET", "/api/nothing", "", 404)]
    [TestCase("GET", "/api/calls/7/history", "", 404)]
    [TestCase("GET", "/api/calls/6f9619ff-8b86-d011-b42d-00cf4fc964ff/history", "", 404)]
    [TestCase("GET", "/api/calls/6f9619ff-8b86-d011-b42d-00cf4fc964ff/suggestion", "", 404)]
    [TestCase("DELETE", "/api/calls", "", 405)]
    public async Task Every_error_is_a_problem_document(string method, string path, string body, int status)
    {
        using var response = await SendRawAsync(new HttpMethod(method), path, body);

        Assert.Multiple(() =>
        {
            Assert.That((int)response.StatusCode, Is.EqualTo(status));
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        });
    }

    [TestCase("\"length\":10", "\"length\":0")]
    [TestCase("\"length\":10", "\"length\":1e400")]
    [TestCase("\"length\":10", "\"length\":\"10\"")]
    [TestCase("\"stayMinutes\":60", "\"stayMinutes\":29")]
    [TestCase("\"stayMinutes\":60", "\"stayMinutes\":20161")]
    [TestCase("\"stayMinutes\":60", "\"stayMinutes\":60,\"priority\":6")]
    [TestCase("\"stayMinutes\":60", "\"stayMinutes\":60,\"priority\":null")]
    [TestCase("\"vesselName\":\"X\"", "\"vesselName\":\"\"")]
    [TestCase("\"vesselName\":\"X\"", "\"vesselName\":null")]
    [TestCase("\"needsShorePower\":false,", "")]
    [TestCase("2027-03-01T10:00:00Z", "0001-01-01T00:00:00+14:00")]
    public async Task Invalid_calls_are_refused(string part, string replacement)
    {
        using var response = await SendRawAsync(HttpMethod.Post, "/api/calls", Call.Replace(part, replacement, StringComparison.Ordinal));

        Assert.That((int)response.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task A_wrong_content_type_and_an_unwelcome_accept_header_still_get_a_problem_document()
    {
        using var wrongType = await SendRawAsync(HttpMethod.Post, "/api/calls", Call, "text/plain");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/nothing");
        request.Headers.Add("Accept", "text/html");
        using var unwelcome = await Client.SendAsync(request);

        Assert.Multiple(() =>
        {
            Assert.That((int)wrongType.StatusCode, Is.EqualTo(415));
            Assert.That(wrongType.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
            Assert.That(unwelcome.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
        });
    }

    [Test]
    public async Task Extreme_calls_and_closures_do_not_stop_the_others_being_served()
    {
        await CreateCallAsync("First day", "0001-01-01T00:00:00Z", stayMinutes: 20160);
        var last = await CreateCallAsync("Last day", "9999-12-31T23:59:00Z", stayMinutes: 20160);
        await CreateCallAsync("Huge", length: 79000000000000000000000000000m, draught: 79000000000000000000000000000m);
        var ordinary = await CreateCallAsync("Ordinary");
        using var closure = await SendAsync(HttpMethod.Post, "/api/closures",
            new { from = "0001-01-01T00:00:00Z", to = "0001-01-02T00:00:00Z", reason = "Long ago" });
        using var forever = await SendAsync(HttpMethod.Post, "/api/closures",
            new { from = "9999-01-01T00:00:00Z", to = "9999-12-31T23:59:59Z", reason = "Far off" });
        using var planned = await PlanAsync(last, "B", "9999-12-31T23:00:00Z");

        string[] paths =
        [
            "/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z",
            "/api/board?from=0001-01-01T00:00:00Z&to=0001-01-03T00:00:00Z",
            "/api/board?from=9999-12-30T00:00:00Z&to=9999-12-31T23:59:59Z",
            $"/api/calls/{Id(last)}/suggestion",
            $"/api/calls/{Id(ordinary)}/suggestion",
            "/api/day-plan",
        ];
        foreach (var path in paths)
        {
            using var response = await Client.GetAsync(new Uri(path, UriKind.Relative));
            Assert.That((int)response.StatusCode, Is.EqualTo(200), path);
        }

        Assert.That((int)planned.StatusCode, Is.EqualTo(422));
        Assert.That((int)forever.StatusCode, Is.EqualTo(201));
    }

    [Test]
    public async Task Health_answers_when_the_database_does()
    {
        using var response = await Client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.That((int)response.StatusCode, Is.EqualTo(200));
    }

    [Test]
    public async Task The_api_is_the_one_the_board_was_generated_from()
    {
        var served = await ReadAsync("/openapi/v1.json");
        var given = JsonNode.Parse(await File.ReadAllTextAsync(ContractPath()))!;

        Assert.Multiple(() =>
        {
            foreach (var part in (string[])["paths", "components"])
            {
                Assert.That(JsonNode.DeepEquals(served[part], given[part]), Is.True, $"{part}: {served[part]!.ToJsonString()}");
            }
        });
    }

    private static string ContractPath()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "SlackWater.slnx")))
        {
            directory = directory.Parent!;
        }

        return Path.Combine(directory.FullName, "web", "openapi.json");
    }
}

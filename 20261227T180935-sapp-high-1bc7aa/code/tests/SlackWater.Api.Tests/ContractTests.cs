using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class ContractTests : ApiTest
{
    private const string ValidCall =
        """{"vesselName":"Meridian","length":80,"draught":3,"needsShorePower":false,"requestedArrival":"2027-03-01T08:00:00Z","stayMinutes":120}""";

    [Test]
    public async Task Api_serves_the_contract_the_board_was_built_on()
    {
        var served = await Api.GetAsync("/openapi/v1.json");
        var given = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "openapi.json")))!;
        Assert.That(JsonNode.DeepEquals(served["paths"], given["paths"]), served["paths"]!.ToJsonString());
        Assert.That(JsonNode.DeepEquals(served["components"], given["components"]), served["components"]!.ToJsonString());
    }

    [Test]
    public async Task Health_answers_when_the_database_does() =>
        Assert.That((await Api.Client.GetAsync("/health")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

    [TestCase("GET", "/api/nothing", HttpStatusCode.NotFound)]
    [TestCase("GET", "/", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/calls", HttpStatusCode.MethodNotAllowed)]
    [TestCase("GET", "/api/calls/no-guid/suggestion", HttpStatusCode.BadRequest)]
    public async Task Wrong_address_or_method_gets_a_problem_document(string method, string path, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Accept.ParseAdd("text/html");
        await SlackWaterApi.ReadProblemAsync(await Api.Client.SendAsync(request), expected);
    }

    [TestCase("")]
    [TestCase("null")]
    [TestCase("[]")]
    [TestCase("{")]
    [TestCase("not json")]
    [TestCase("{}")]
    public async Task Body_that_is_no_call_is_refused(string body) => await AssertRefusedAsync(body);

    [TestCase("\"Meridian\"", "null")]
    [TestCase("\"Meridian\"", "\"\"")]
    [TestCase("\"Meridian\"", "\"a\\u0000b\"")]
    [TestCase("\"Meridian\"", "\"\\ud800\"")]
    [TestCase("\"length\":80", "\"length\":0")]
    [TestCase("\"length\":80", "\"length\":\"80\"")]
    [TestCase("\"length\":80", "\"length\":1e400")]
    [TestCase("\"draught\":3", "\"draught\":-3")]
    [TestCase("\"needsShorePower\":false,", "")]
    [TestCase("2027-03-01T08:00:00Z", "2027-02-30T08:00:00Z")]
    [TestCase("2027-03-01T08:00:00Z", "0001-01-01T00:00:00+05:00")]
    [TestCase(":120", ":29")]
    [TestCase(":120", ":20161")]
    [TestCase(":120", ":60.5")]
    [TestCase(":120", ":120,\"priority\":0")]
    [TestCase(":120", ":120,\"priority\":6")]
    [TestCase(":120", ":120,\"priority\":null")]
    public async Task Call_outside_the_limits_is_refused(string part, string replacement) =>
        await AssertRefusedAsync(ValidCall.Replace(part, replacement, StringComparison.Ordinal));

    [Test]
    public async Task Name_may_have_100_characters_but_not_101()
    {
        await SlackWaterApi.ReadAsync(await PostCallAsync(ValidCall.Replace("Meridian", new string('x', 100), StringComparison.Ordinal)), HttpStatusCode.Created);
        await SlackWaterApi.ReadProblemAsync(await PostCallAsync(ValidCall.Replace("Meridian", new string('x', 101), StringComparison.Ordinal)), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Other_media_type_gets_a_problem_document()
    {
        using var content = new StringContent(ValidCall, Encoding.UTF8, "text/plain");
        await SlackWaterApi.ReadProblemAsync(await Api.Client.PostAsync("/api/calls", content), HttpStatusCode.UnsupportedMediaType);
    }

    [Test]
    public async Task Extreme_calls_and_closures_do_not_stop_the_others()
    {
        var extremes = new List<string?>();
        foreach (var (requested, size) in new[]
        {
            ("0001-01-01T00:00:00Z", "79228162514264337593543950335"),
            ("9999-12-31T23:59:59.9999999Z", "0.0000000000000000000000000001"),
            ("2027-03-01T08:00:00.1234567Z", "79228162514264337593543950335"),
        })
        {
            var body = ValidCall.Replace("2027-03-01T08:00:00Z", requested, StringComparison.Ordinal)
                .Replace(":80", $":{size}", StringComparison.Ordinal).Replace(":3", $":{size}", StringComparison.Ordinal).Replace(":120", ":20160", StringComparison.Ordinal);
            extremes.Add((string?)(await SlackWaterApi.ReadAsync(await PostCallAsync(body), HttpStatusCode.Created))["id"]);
        }

        using var forever = Json("""{"from":"0001-01-01T00:00:00Z","to":"2027-03-01T07:00:00Z","reason":"Building the harbour"}""");
        await SlackWaterApi.ReadAsync(await Api.Client.PostAsync("/api/closures", forever), HttpStatusCode.Created);
        var ordinary = await Api.CreateCallAsync();

        foreach (var id in extremes)
        {
            Assert.That((await Api.GetAsync($"/api/calls/{id}/suggestion"))["slot"], Is.Null);
        }

        Assert.That((await Api.GetAsync($"/api/calls/{ordinary["id"]}/suggestion"))["slot"], Is.Not.Null);
        Assert.That((await Api.GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z"))["calls"]!.AsArray(), Has.Count.EqualTo(4));
        var plan = await Api.GetAsync("/api/day-plan");
        Assert.That((string?)plan["stays"]!.AsArray().Single()!["callId"], Is.EqualTo((string?)ordinary["id"]));
        Assert.That(plan["leftOut"]!.AsArray(), Has.Count.EqualTo(3));
        await SlackWaterApi.ReadProblemAsync(await Api.PlanAsync(ordinary, "A", "9999-12-31T23:59:59Z"), HttpStatusCode.UnprocessableEntity);
        await SlackWaterApi.ReadProblemAsync(await Api.PlanAsync(ordinary, "A", "0001-01-01T00:00:00Z"), HttpStatusCode.UnprocessableEntity);
    }

    private async Task AssertRefusedAsync(string body)
    {
        await SlackWaterApi.ReadProblemAsync(await PostCallAsync(body), HttpStatusCode.BadRequest);
        Assert.That(await Api.CountAsync("calls"), Is.Zero);
    }

    private async Task<HttpResponseMessage> PostCallAsync(string body)
    {
        using var content = Json(body);
        return await Api.Client.PostAsync("/api/calls", content);
    }

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");
}

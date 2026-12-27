using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class RobustnessTests : ApiTest
{
    [Test]
    public async Task Health_answers() =>
        Assert.That((await Client.GetAsync("/health")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

    [TestCase("GET", "/api/nothing", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/not-an-id/history", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/calls", HttpStatusCode.MethodNotAllowed)]
    [TestCase("GET", "/api/board", HttpStatusCode.BadRequest)]
    public async Task Every_error_is_a_problem_document_whatever_the_client_accepts(string method, string address, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), address);
        request.Headers.Accept.ParseAdd("text/html");

        await (await Client.SendAsync(request)).ReadProblemAsync(expected);
    }

    [TestCase("", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("null", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("{\"vesselName\":", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("{}", "text/plain", HttpStatusCode.UnsupportedMediaType)]
    public async Task A_body_that_is_not_the_expected_json_is_a_problem(string body, string type, HttpStatusCode expected) =>
        await (await Client.PostAsync("/api/calls", new StringContent(body, Encoding.UTF8, type))).ReadProblemAsync(expected);

    [Test]
    public async Task Extreme_calls_and_closures_do_not_stop_the_others()
    {
        const string first = "0001-01-01T00:00:00Z", last = "9999-12-31T23:59:59.9999999Z";
        var ordinary = await CreateCallAsync();
        var largest = decimal.MaxValue;
        var extremes = new[]
        {
            await CreateCallAsync(("requestedArrival", first), ("stayMinutes", 20160)),
            await CreateCallAsync(("requestedArrival", last), ("stayMinutes", 20160)),
            await CreateCallAsync(("length", largest), ("draught", largest), ("priority", 5)),
        };
        await (await TryCloseAsync(first, "0001-01-02T00:00:00Z")).ReadAsync(HttpStatusCode.Created);
        await (await TryCloseAsync("9999-12-31T00:00:00Z", last)).ReadAsync(HttpStatusCode.Created);

        foreach (var call in extremes)
        {
            Assert.That((await GetAsync($"/api/calls/{call.Text("id")}/suggestion"))["slot"], Is.Null);
            await (await TryPlanAsync(call, "A", first)).ReadProblemAsync(HttpStatusCode.UnprocessableEntity);
            await (await TryPlanAsync(call, "A", last)).ReadProblemAsync(HttpStatusCode.UnprocessableEntity);
        }

        var proposal = await GetAsync("/api/day-plan");
        Assert.That(proposal.Items("stays").Single().Text("callId"), Is.EqualTo(ordinary.Text("id")));
        Assert.That((await GetBoardAsync()).Items("calls"), Has.Count.EqualTo(4));
        await GetBoardAsync(first, "0001-01-05T00:00:00Z");
        await GetBoardAsync("9999-12-30T00:00:00Z", last);
    }

    [Test]
    public async Task The_described_contract_is_the_one_the_board_uses()
    {
        var served = await GetAsync("/openapi/v1.json");
        var agreed = JsonNode.Parse(await File.ReadAllTextAsync(FindContract()))!.AsObject();

        Assert.Multiple(() =>
        {
            Assert.That(JsonNode.DeepEquals(served["paths"], agreed["paths"]), "paths");
            Assert.That(JsonNode.DeepEquals(served["components"], agreed["components"]), "components");
        });
    }

    private static string FindContract()
    {
        var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "web", "openapi.json")))
        {
            folder = folder.Parent ?? throw new FileNotFoundException("web/openapi.json is not above the test folder.");
        }

        return Path.Combine(folder.FullName, "web", "openapi.json");
    }
}

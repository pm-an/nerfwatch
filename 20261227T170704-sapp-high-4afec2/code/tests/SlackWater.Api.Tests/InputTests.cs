using System.Runtime.CompilerServices;
using System.Text;
using static SlackWater.Api.Tests.HarbourApi;

namespace SlackWater.Api.Tests;

public sealed class InputTests : ApiTest
{
    private static readonly object[] InvalidCalls =
    [
        new { vesselName = "" }, new { vesselName = "   " }, new { vesselName = (string?)null }, new { vesselName = new string('a', 101) },
        new { vesselName = "a\0b" }, new { length = 0 }, new { length = "80" }, new { draught = -1 }, new { draught = (int?)null },
        new { needsShorePower = "no" }, new { stayMinutes = 29 }, new { stayMinutes = 20161 }, new { stayMinutes = 60.5 },
        new { stayMinutes = 1e12 }, new { priority = 0 }, new { priority = 6 }, new { priority = 1.5 },
        new { requestedArrival = "tomorrow" }, new { requestedArrival = "01/03/2027" }, new { requestedArrival = 5 },
        new { requestedArrival = "2027-02-30T10:00:00Z" }, new { requestedArrival = "0001-01-01T00:00:00+05:00" },
    ];

    private static readonly string[] UnreadableBodies =
        ["", "{", "null", "[]", "{}", "nonsense", """{"vesselName":"\ud800"}""", """{"length":1e999}"""];

    [Test]
    public async Task Invalid_calls_are_refused_and_not_stored()
    {
        foreach (var changes in InvalidCalls)
        {
            await AssertProblemAsync(await Api.Client.PostAsync("api/calls", Body(NewCall(changes))), HttpStatusCode.BadRequest);
        }

        foreach (var body in UnreadableBodies)
        {
            await AssertProblemAsync(await Api.Client.PostAsync("api/calls", Body(body)), HttpStatusCode.BadRequest);
        }

        Assert.That(await Api.CountAsync("ship_calls"), Is.Zero);
    }

    [Test]
    public async Task Values_at_the_limits_are_accepted()
    {
        await Api.CreateCallAsync(new { vesselName = new string('a', 100), stayMinutes = 30, priority = 1 });
        await Api.CreateCallAsync(new { vesselName = "Ø", stayMinutes = 20160, priority = 5, length = 0.001 });
        Assert.That((await Api.CloseAsync("2027-03-01T00:00Z", "2027-03-01T00:01Z", new string('r', 200))).StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

    [Test]
    public async Task Time_without_an_offset_is_utc()
    {
        var call = await Api.CreateCallAsync(new { requestedArrival = "2027-03-01T10:00:00" });
        Assert.That(call["requestedArrival"]!.GetValue<string>(), Is.EqualTo("2027-03-01T10:00:00Z"));
    }

    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T10:00:00Z", "Fog")]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T09:00:00Z", "Fog")]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T11:00:00Z", "")]
    public async Task Invalid_closures_are_refused(string from, string to, string reason) =>
        await AssertProblemAsync(await Api.CloseAsync(from, to, reason), HttpStatusCode.BadRequest);

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:01Z")]
    [TestCase("?from=yesterday&to=today")]
    public async Task Invalid_periods_are_refused(string query) =>
        await AssertProblemAsync(await Api.Client.GetAsync($"api/board{query}"), HttpStatusCode.BadRequest);

    [Test]
    public async Task Period_may_be_31_days() => await Api.GetBoardAsync("2027-03-01T00:00:00Z", "2027-04-01T00:00:00Z");

    [TestCase("GET", "nowhere", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "api/calls", HttpStatusCode.MethodNotAllowed)]
    [TestCase("GET", "api/calls/not-an-id/history", HttpStatusCode.BadRequest)]
    [TestCase("GET", "api/calls/00000000-0000-0000-0000-000000000000/history", HttpStatusCode.NotFound)]
    [TestCase("GET", "api/calls/00000000-0000-0000-0000-000000000000/suggestion", HttpStatusCode.NotFound)]
    public async Task Failures_are_problem_documents_whatever_the_client_accepts(string method, string address, HttpStatusCode status)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), address);
        request.Headers.Add("Accept", "text/html");
        await AssertProblemAsync(await Api.Client.SendAsync(request), status);
    }

    [Test]
    public async Task Body_of_another_type_is_refused()
    {
        using var body = new StringContent("vesselName=Aurora", Encoding.UTF8, "text/plain");
        await AssertProblemAsync(await Api.Client.PostAsync("api/calls", body), HttpStatusCode.UnsupportedMediaType);
    }

    [Test]
    public async Task Health_is_good_while_the_database_answers() =>
        Assert.That((await Api.Client.GetAsync("health")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

    [Test]
    public async Task Api_is_the_one_the_board_was_generated_from()
    {
        var served = await Api.GetAsync("openapi/v1.json");
        var agreed = JsonNode.Parse(await File.ReadAllTextAsync(ContractPath()))!;

        // The generator also writes the default of the priority, which the agreed file leaves out.
        served["components"]!["schemas"]!["CreateCallCommand"]!["properties"]!["priority"]!.AsObject().Remove("default");
        Assert.Multiple(() =>
        {
            Assert.That(JsonNode.DeepEquals(served["paths"], agreed["paths"]), Is.True);
            Assert.That(JsonNode.DeepEquals(served["components"], agreed["components"]), Is.True);
        });
    }

    private static string ContractPath([CallerFilePath] string here = "") =>
        Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "web", "openapi.json");
}

using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public class CallTests : ApiTest
{
    [Test]
    public async Task ANewCallWaitsAndLeavesAnEventAndAMessage()
    {
        var call = await Api.CreateCallAsync(requested: "2027-03-01T11:00:00+01:00", priority: 3);

        Assert.Multiple(async () =>
        {
            Assert.That(call.GetProperty("status").GetString(), Is.EqualTo("Waiting"));
            Assert.That(call.GetProperty("revision").GetInt32(), Is.EqualTo(1));
            Assert.That(call.GetProperty("requestedArrival").GetString(), Is.EqualTo("2027-03-01T10:00:00Z"));
            Assert.That(call.GetProperty("plannedBerth").ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Null));
            Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(1));
            Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(1));
        });
    }

    [TestCase("vesselName", "\"\"")]
    [TestCase("vesselName", "\"a\\u0000b\"")]
    [TestCase("vesselName", "\"\\ud800\"")]
    [TestCase("vesselName", "null")]
    [TestCase("length", "0")]
    [TestCase("length", "\"80\"")]
    [TestCase("length", "1e400")]
    [TestCase("draught", "-1")]
    [TestCase("needsShorePower", "null")]
    [TestCase("requestedArrival", "\"tomorrow\"")]
    [TestCase("requestedArrival", "\"0001-01-01T00:00:00+05:00\"")]
    [TestCase("stayMinutes", "29")]
    [TestCase("stayMinutes", "20161")]
    [TestCase("priority", "6")]
    [TestCase("priority", "1.5")]
    public async Task InvalidInputIsABadRequest(string field, string value)
    {
        var fields = new Dictionary<string, string>
        {
            ["vesselName"] = "\"Tern\"",
            ["length"] = "80",
            ["draught"] = "4",
            ["needsShorePower"] = "false",
            ["requestedArrival"] = "\"2027-03-01T10:00:00Z\"",
            ["stayMinutes"] = "60",
            ["priority"] = "1",
        };
        fields[field] = value;
        var body = "{" + string.Join(",", fields.Select(pair => $"\"{pair.Key}\":{pair.Value}")) + "}";

        var response = await Api.Client.PostAsync(
            new Uri("/api/calls", UriKind.Relative), new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        await Api.ProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.That(await Api.CountAsync("calls"), Is.Zero);
    }

    [TestCase("GET", "/api/nothing", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/not-an-id/history", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/00000000-0000-0000-0000-000000000001/history", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/00000000-0000-0000-0000-000000000001/suggestion", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/calls", HttpStatusCode.MethodNotAllowed)]
    [TestCase("POST", "/api/calls", HttpStatusCode.UnsupportedMediaType)]
    [TestCase("GET", "/api/board", HttpStatusCode.BadRequest)]
    [TestCase("GET", "/api/board?from=2027-03-01T00:00:00Z&to=2027-03-01T00:00:00Z", HttpStatusCode.BadRequest)]
    [TestCase("GET", "/api/board?from=2027-03-01T00:00:00Z&to=2027-04-01T00:05:00Z", HttpStatusCode.BadRequest)]
    [TestCase("GET", "/api/board?from=yesterday&to=2027-03-02T00:00:00Z", HttpStatusCode.BadRequest)]
    public async Task EveryErrorIsAProblemDocument(string method, string url, HttpStatusCode status)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        request.Headers.Add("Accept", "text/html");
        if (method == "POST")
        {
            request.Content = new StringContent("plain");
        }

        await Api.ProblemAsync(await Api.Client.SendAsync(request), status);
    }

    [TestCase("2027-03-01T10:00:00Z", 180, "B", "2027-03-01T16:45:00Z")]
    [TestCase("2027-03-01T08:00:00Z", 540, "A", "2027-03-01T08:00:00Z")]
    public async Task TheSuggestionComesFromTheSeed(string requested, int stay, string berth, string arrival)
    {
        var call = await Api.CreateCallAsync(requested, stay);

        var slot = (await Api.GetAsync($"/api/calls/{Api.Id(call)}/suggestion")).GetProperty("slot");

        Assert.Multiple(() =>
        {
            Assert.That(slot.GetProperty("berth").GetString(), Is.EqualTo(berth));
            Assert.That(slot.GetProperty("arrival").GetString(), Is.EqualTo(arrival));
        });
    }

    [Test]
    public async Task APlanIsSavedOnceForTheRevisionThatWasRead()
    {
        var call = await Api.CreateCallAsync();

        var planned = await Api.ReadAsync(await Api.PlanAsync(call, "B", "2027-03-01T16:45:00Z"));
        var stale = await Api.PlanAsync(call, "B", "2027-03-01T16:45:00Z");

        await Api.ProblemAsync(stale, HttpStatusCode.Conflict);
        Assert.Multiple(async () =>
        {
            Assert.That(planned.GetProperty("status").GetString(), Is.EqualTo("Planned"));
            Assert.That(planned.GetProperty("revision").GetInt32(), Is.EqualTo(2));
            Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task ABrokenRuleNamesItsCodesAndChangesNothing()
    {
        var call = await Api.CreateCallAsync();

        var problem = await Api.ProblemAsync(
            await Api.PlanAsync(call, "B", "2027-03-01T12:00:00Z"), HttpStatusCode.UnprocessableEntity);

        string[] expected1 = ["channel.depth", "berth.depth"];
        Assert.Multiple(async () =>
        {
            Assert.That(
                problem.GetProperty("violations").EnumerateArray().Select(code => code.GetString()),
                Is.EqualTo(expected1));
            Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task BadInputComesBeforeUnknownCallAndStaleRevision()
    {
        var unknown = $"/api/calls/{Guid.NewGuid()}/plan";
        var call = await Api.CreateCallAsync();

        await Api.ProblemAsync(
            await Api.Client.PutAsJsonAsync(unknown, new { berth = "Z", arrival = "2027-03-01T12:00:00Z", expectedRevision = 1 }),
            HttpStatusCode.BadRequest);
        await Api.ProblemAsync(
            await Api.Client.PutAsJsonAsync(unknown, new { berth = "B\0", arrival = "2027-03-01T12:00:00Z", expectedRevision = 1 }),
            HttpStatusCode.BadRequest);
        await Api.ProblemAsync(
            await Api.Client.PutAsJsonAsync(unknown, new { berth = "B", arrival = "2027-03-01T12:00:00Z", expectedRevision = 1 }),
            HttpStatusCode.NotFound);
        await Api.ProblemAsync(await Api.PlanAsync(call, "B", "2027-03-01T12:00:00Z", revision: 7), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task ACancelledCallCanNeitherBePlannedNorCancelledAgain()
    {
        var call = await Api.CreateCallAsync();
        var url = $"/api/calls/{Api.Id(call)}/cancel";

        var cancelled = await Api.ReadAsync(await Api.Client.PostAsJsonAsync(url, new { expectedRevision = 1 }));

        await Api.ProblemAsync(await Api.Client.PostAsJsonAsync(url, new { expectedRevision = 2 }), HttpStatusCode.Conflict);
        await Api.ProblemAsync(await Api.PlanAsync(cancelled, "B", "2027-03-01T16:45:00Z"), HttpStatusCode.Conflict);
        var history = await Api.GetAsync($"/api/calls/{Api.Id(call)}/history");
        string[] expected2 = ["Cancelled", "Created"];
        Assert.That(
            history.EnumerateArray().Select(entry => entry.GetProperty("kind").GetString()),
            Is.EqualTo(expected2));
    }

    [Test]
    public async Task OfTwoShipsCompetingForTheSameTimeOnlyOneGetsIt()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await Api.ResetAsync();
            var calls = new[] { await Api.CreateCallAsync(), await Api.CreateCallAsync(), await Api.CreateCallAsync() };

            var answers = await Task.WhenAll(
                Api.PlanAsync(calls[0], "A", "2027-03-01T16:45:00Z"),
                Api.PlanAsync(calls[1], "B", "2027-03-01T16:45:00Z"),
                Api.PlanAsync(calls[2], "C", "2027-03-01T16:45:00Z"));

            Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        }
    }
}

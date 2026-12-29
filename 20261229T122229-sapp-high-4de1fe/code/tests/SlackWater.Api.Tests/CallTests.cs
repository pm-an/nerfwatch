using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTest
{
    [Test]
    public async Task Suggests_and_plans_a_new_call()
    {
        var call = await CreateCallAsync(requested: "2027-03-01T11:00:00+01:00");

        var suggestion = await GetAsync($"/api/calls/{Id(call)}/suggestion");
        var planned = await ReadAsync(await PlanAsync(call, "B", "2027-03-01T16:45:00Z"), HttpStatusCode.OK);

        Assert.Multiple(() =>
        {
            Assert.That((string?)call["requestedArrival"], Is.EqualTo("2027-03-01T10:00:00Z"));
            Assert.That((string?)call["status"], Is.EqualTo("Waiting"));
            Assert.That((int)call["priority"]!, Is.EqualTo(1));
            Assert.That((string?)suggestion["slot"]!["berth"], Is.EqualTo("B"));
            Assert.That((string?)suggestion["slot"]!["arrival"], Is.EqualTo("2027-03-01T16:45:00Z"));
            Assert.That((string?)planned["status"], Is.EqualTo("Planned"));
            Assert.That((int)planned["revision"]!, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task Writes_one_event_and_one_message_for_every_change()
    {
        var call = await CreateCallAsync();
        await PlanAsync(call, "B", "2027-03-01T16:45:00Z");
        await PlanAsync(call, "B", "2027-03-01T16:50:00Z", revision: 2);
        await Client.PostAsJsonAsync($"/api/calls/{Id(call)}/cancel", new { expectedRevision = 3 });

        var history = await GetAsync($"/api/calls/{Id(call)}/history");

        string[] kinds = ["Cancelled", "Replanned", "Planned", "Created"];
        Assert.That(history.AsArray().Select(entry => (string?)entry!["kind"]),
            Is.EqualTo(kinds));
        Assert.That(await JournalAsync(), Is.EqualTo((4, 4)));
    }

    [Test]
    public async Task Names_every_broken_rule_and_changes_nothing()
    {
        var call = await CreateCallAsync();

        var problem = await ProblemAsync(await PlanAsync(call, "B", "2027-03-01T12:45:00Z"), HttpStatusCode.UnprocessableEntity);

        string[] codes = ["channel.depth", "berth.depth"];
        Assert.That(problem["violations"]!.AsArray().Select(code => (string?)code),
            Is.EquivalentTo(codes));
        Assert.That(await JournalAsync(), Is.EqualTo((1, 1)));
    }

    [Test]
    public async Task Refuses_a_stale_revision_and_a_cancelled_call()
    {
        var call = await CreateCallAsync();
        await ProblemAsync(await PlanAsync(call, "B", "2027-03-01T16:45:00Z", revision: 7), HttpStatusCode.Conflict);
        var cancel = $"/api/calls/{Id(call)}/cancel";
        await Client.PostAsJsonAsync(cancel, new { expectedRevision = 1 });

        await ProblemAsync(await Client.PostAsJsonAsync(cancel, new { expectedRevision = 2 }), HttpStatusCode.Conflict);
        await ProblemAsync(await PlanAsync(call, "B", "2027-03-01T16:45:00Z", revision: 2), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Checks_input_before_existence_and_existence_before_revision()
    {
        var unknown = $"/api/calls/{Guid.NewGuid()}/plan";
        var call = await CreateCallAsync();

        await ProblemAsync(
            await Client.PutAsJsonAsync(unknown, new { berth = "Z", arrival = "2027-03-01T16:45:00Z", expectedRevision = 1 }),
            HttpStatusCode.BadRequest);
        await ProblemAsync(
            await Client.PutAsJsonAsync(unknown, new { berth = "A", arrival = "2027-03-01T16:45:00Z", expectedRevision = 1 }),
            HttpStatusCode.NotFound);
        await ProblemAsync(await PlanAsync(call, "Z", "2027-03-01T16:45:00Z", revision: 9), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Never_lets_two_ships_take_the_same_water()
    {
        JsonNode[] calls = [await CreateCallAsync("One"), await CreateCallAsync("Two")];

        var answers = await Task.WhenAll(calls.Select(call => PlanAsync(call, "B", "2027-03-01T16:45:00Z")));

        HttpStatusCode[] expected = [HttpStatusCode.OK, HttpStatusCode.UnprocessableEntity];
        Assert.That(answers.Select(answer => answer.StatusCode), Is.EquivalentTo(expected));
    }

    [TestCase("vesselName", "\"\"")]
    [TestCase("vesselName", "\"a\\u0000b\"")]
    [TestCase("vesselName", "\"a\\ud800\"")]
    [TestCase("length", "0")]
    [TestCase("draught", "-1")]
    [TestCase("stayMinutes", "29")]
    [TestCase("stayMinutes", "20161")]
    [TestCase("priority", "6")]
    [TestCase("requestedArrival", "\"tomorrow\"")]
    [TestCase("needsShorePower", "null")]
    public async Task Refuses_invalid_input(string field, string value)
    {
        var fields = new Dictionary<string, string>
        {
            ["vesselName"] = "\"Tern\"",
            ["length"] = "80",
            ["draught"] = "5",
            ["needsShorePower"] = "false",
            ["requestedArrival"] = "\"2027-03-01T10:00:00Z\"",
            ["stayMinutes"] = "60",
            [field] = value,
        };
        var json = "{" + string.Join(',', fields.Select(pair => $"\"{pair.Key}\":{pair.Value}")) + "}";

        var response = await Client.PostAsync("/api/calls", new StringContent(json, null, "application/json"));

        await ProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.That(await JournalAsync(), Is.EqualTo((0, 0)));
    }

    [TestCase("GET", "/api/nothing", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/calls", HttpStatusCode.MethodNotAllowed)]
    [TestCase("POST", "/api/calls", HttpStatusCode.UnsupportedMediaType)]
    public async Task Answers_every_error_with_a_problem_document(string method, string path, HttpStatusCode status)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Accept.ParseAdd("text/html");
        request.Content = method == "POST" ? new StringContent("words") : null;

        await ProblemAsync(await Client.SendAsync(request), status);
    }

    [Test]
    public async Task Reports_health_when_the_database_answers()
    {
        var response = await Client.GetAsync("/health");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}

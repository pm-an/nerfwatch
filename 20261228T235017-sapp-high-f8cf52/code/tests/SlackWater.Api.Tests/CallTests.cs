using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTest
{
    [Test]
    public async Task AnswersANewCallInUtc()
    {
        var call = await CreateCallAsync(NewCall(requested: "2027-03-01T08:00:00+02:00"));

        Assert.Multiple(() =>
        {
            Assert.That(call.GetProperty("requestedArrival").GetString(), Is.EqualTo("2027-03-01T06:00:00Z"));
            Assert.That(call.GetProperty("status").GetString(), Is.EqualTo("Waiting"));
            Assert.That(call.GetProperty("revision").GetInt32(), Is.EqualTo(1));
            Assert.That(call.GetProperty("plannedBerth").GetString(), Is.Null);
        });
    }

    [TestCase("vesselName", "\"\"")]
    [TestCase("vesselName", "null")]
    [TestCase("vesselName", """ "a\u0000b" """)]
    [TestCase("vesselName", """ "\ud800" """)]
    [TestCase("length", "0")]
    [TestCase("length", "\"80\"")]
    [TestCase("draught", "-1")]
    [TestCase("stayMinutes", "29")]
    [TestCase("stayMinutes", "20161")]
    [TestCase("priority", "6")]
    [TestCase("requestedArrival", "\"tomorrow\"")]
    public async Task RefusesInvalidInput(string property, string json)
    {
        var fields = new Dictionary<string, string>
        {
            ["vesselName"] = "\"Morning Star\"",
            ["length"] = "80",
            ["draught"] = "3",
            ["needsShorePower"] = "false",
            ["requestedArrival"] = "\"2027-03-01T06:00:00Z\"",
            ["stayMinutes"] = "180",
            [property] = json,
        };
        var body = string.Join(',', fields.Select(field => $"\"{field.Key}\":{field.Value}"));
        using var content = new StringContent($"{{{body}}}", System.Text.Encoding.UTF8, "application/json");

        await ProblemAsync(await Client.PostAsync(new Uri("/api/calls", UriKind.Relative), content), HttpStatusCode.BadRequest);
        Assert.That(await CountAsync("calls"), Is.Zero);
    }

    [Test]
    public async Task SuggestsTheFirstSlotInTheShortestBerth()
    {
        var call = await CreateCallAsync(NewCall(requested: "2027-03-01T10:00:00Z", draught: 6.4));

        var slot = (await GetAsync($"/api/calls/{Id(call)}/suggestion")).GetProperty("slot");

        Assert.Multiple(() =>
        {
            Assert.That(slot.GetProperty("berth").GetString(), Is.EqualTo("B"));
            Assert.That(slot.GetProperty("arrival").GetString(), Is.EqualTo("2027-03-01T16:45:00Z"));
        });
    }

    [Test]
    public async Task SuggestsNoSlotBeyondTheTides()
    {
        var call = await CreateCallAsync(NewCall(requested: "9999-12-31T23:00:00Z", stayMinutes: 20160));

        var suggestion = await GetAsync($"/api/calls/{Id(call)}/suggestion");

        Assert.That(suggestion.GetProperty("slot").ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Null));
    }

    [Test]
    public async Task KeepsAHistoryEventAndAnOutboxMessagePerChange()
    {
        var call = await CreateCallAsync();
        await ReadAsync(await PlanAsync(call, "A", "2027-03-01T06:00:00Z"));
        await ReadAsync(await PlanAsync(call, "C", "2027-03-01T06:00:00Z", 2));
        await ReadAsync(await Client.PostAsJsonAsync($"/api/calls/{Id(call)}/cancel", new { expectedRevision = 3 }));

        var history = await GetAsync($"/api/calls/{Id(call)}/history");

        Assert.That(Strings(history, "kind"), Is.EqualTo(Texts("Cancelled", "Replanned", "Planned", "Created")));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(4));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(4));
    }

    [Test]
    public async Task RefusesAnOldRevisionAndChangesNothing()
    {
        var call = await CreateCallAsync();
        await ReadAsync(await PlanAsync(call, "A", "2027-03-01T06:00:00Z"));

        await ProblemAsync(await PlanAsync(call, "C", "2027-03-01T06:00:00Z"), HttpStatusCode.Conflict);

        Assert.That(await CountAsync("call_events"), Is.EqualTo(2));
    }

    [Test]
    public async Task NamesEveryBrokenRule()
    {
        var call = await CreateCallAsync(NewCall(length: 100, draught: 8));

        var problem = await ProblemAsync(
            await PlanAsync(call, "B", "2027-03-01T12:00:00Z"), HttpStatusCode.UnprocessableEntity);

        Assert.That(
            Strings(problem.GetProperty("violations")),
            Is.EquivalentTo(Texts("berth.length", "channel.depth", "berth.depth")));
    }

    [Test]
    public async Task ChecksInputBeforeTheCallAndTheCallBeforeTheRules()
    {
        var unknown = $"/api/calls/{Guid.NewGuid()}/plan";
        var badBerth = new { berth = "Z", arrival = "2027-03-01T06:00:00Z", expectedRevision = 1 };
        var badTime = new { berth = "A", arrival = "2027-03-01T00:00:00Z", expectedRevision = 1 };

        await ProblemAsync(await Client.PutAsJsonAsync(unknown, badBerth), HttpStatusCode.BadRequest);
        await ProblemAsync(await Client.PutAsJsonAsync(unknown, badTime), HttpStatusCode.NotFound);
    }

    [Test]
    public async Task TreatsACancelledCallAsAConflict()
    {
        var call = await CreateCallAsync();
        await ReadAsync(await Client.PostAsJsonAsync($"/api/calls/{Id(call)}/cancel", new { expectedRevision = 1 }));

        await ProblemAsync(await PlanAsync(call, "A", "2027-03-01T06:00:00Z", 2), HttpStatusCode.Conflict);
        await ProblemAsync(
            await Client.PostAsJsonAsync($"/api/calls/{Id(call)}/cancel", new { expectedRevision = 2 }),
            HttpStatusCode.Conflict);
    }

    [Test]
    public async Task NeverGivesOneBerthToTwoCompetingRequests()
    {
        List<System.Text.Json.JsonElement> calls =
            [await CreateCallAsync(), await CreateCallAsync(), await CreateCallAsync()];

        var responses = await Task.WhenAll(calls.Select(call => PlanAsync(call, "A", "2027-03-01T06:00:00Z")));

        var statuses = responses.Select(response => response.StatusCode).Order().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(statuses[0], Is.EqualTo(HttpStatusCode.OK));
            Assert.That(statuses.Skip(1), Is.All.EqualTo(HttpStatusCode.UnprocessableEntity));
        });
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTest
{
    private static readonly Guid UnknownId = Guid.NewGuid();

    [Test]
    public async Task Creates_a_waiting_call_with_the_lowest_priority_by_default()
    {
        using var response = await PostCallAsync(new JsonObject());
        var call = await ReadAsync(response);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That((string?)call["status"], Is.EqualTo("Waiting"));
        Assert.That((int?)call["priority"], Is.EqualTo(1));
        Assert.That((int?)call["revision"], Is.EqualTo(1));
        Assert.That(call["plannedBerth"], Is.Null);
        Assert.That(call["plannedArrival"], Is.Null);
    }

    [Test]
    public async Task Answers_in_utc()
    {
        using var response = await PostCallAsync(new JsonObject { ["requestedArrival"] = "2027-03-01T11:30:00+01:30" });

        Assert.That((string?)(await ReadAsync(response))["requestedArrival"], Is.EqualTo("2027-03-01T10:00:00Z"));
    }

    [TestCase("vesselName", "\"\"")]
    [TestCase("vesselName", "null")]
    [TestCase("vesselName", "\"a\\u0000b\"")]
    [TestCase("length", "0")]
    [TestCase("length", "\"80\"")]
    [TestCase("length", "1e300")]
    [TestCase("draught", "-1")]
    [TestCase("requestedArrival", "\"soon\"")]
    [TestCase("requestedArrival", "\"0001-01-01T00:00:00+14:00\"")]
    [TestCase("stayMinutes", "29")]
    [TestCase("stayMinutes", "20161")]
    [TestCase("stayMinutes", "30.5")]
    [TestCase("priority", "0")]
    [TestCase("priority", "6")]
    public async Task Refuses_invalid_input(string field, string value)
    {
        using var response = await PostCallAsync(new JsonObject { [field] = JsonNode.Parse(value) });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.That(await CountAsync("calls"), Is.Zero);
    }

    [Test]
    public async Task Limits_the_vessel_name_to_100_characters()
    {
        using var longest = await PostCallAsync(new JsonObject { ["vesselName"] = new string('a', 100) });
        using var tooLong = await PostCallAsync(new JsonObject { ["vesselName"] = new string('a', 101) });

        Assert.That(longest.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        await AssertProblemAsync(tooLong, HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Refuses_a_call_without_a_required_field()
    {
        using var response = await Client.PostAsJsonAsync("/api/calls", new { vesselName = "Aurora", length = 80 });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [TestCase(180, "B", "2027-03-01T16:45:00Z")]
    [TestCase(300, null, null)]
    public async Task Suggests_the_first_slot_that_the_water_allows(int stayMinutes, string? berth, string? arrival)
    {
        var call = await CreateCallAsync(stayMinutes: stayMinutes, draught: 6.4);

        var slot = (await GetAsync($"/api/calls/{call["id"]}/suggestion"))["slot"];

        Assert.That((string?)slot?["berth"], Is.EqualTo(berth));
        Assert.That((string?)slot?["arrival"], Is.EqualTo(arrival));
    }

    [Test]
    public async Task Suggests_a_slot_around_other_ships_and_their_turnaround()
    {
        await PlanSuccessfullyAsync(await CreateCallAsync(stayMinutes: 120), "A", "2027-03-01T10:00:00Z");

        // Berth A is the shortest that fits this ship, so it would go there if the berth were free.
        var call = await CreateCallAsync(requestedArrival: "2027-03-01T11:00:00Z", stayMinutes: 600, length: 100);
        var slot = (await GetAsync($"/api/calls/{call["id"]}/suggestion"))["slot"]!;

        Assert.That((string?)slot["berth"], Is.EqualTo("C"));
        Assert.That((string?)slot["arrival"], Is.EqualTo("2027-03-01T11:00:00Z"));
    }

    [Test]
    public async Task Plans_a_call_and_replans_it_over_its_own_earlier_place()
    {
        var planned = await PlanSuccessfullyAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");
        var replanned = await PlanSuccessfullyAsync(planned, "B", "2027-03-01T17:00:00Z");

        Assert.That((string?)planned["status"], Is.EqualTo("Planned"));
        Assert.That((string?)planned["plannedBerth"], Is.EqualTo("B"));
        Assert.That((string?)planned["plannedArrival"], Is.EqualTo("2027-03-01T16:45:00Z"));
        Assert.That((int?)planned["revision"], Is.EqualTo(2));
        Assert.That((string?)replanned["plannedArrival"], Is.EqualTo("2027-03-01T17:00:00Z"));
        Assert.That((int?)replanned["revision"], Is.EqualTo(3));
    }

    [Test]
    public async Task Names_every_broken_rule_and_changes_nothing()
    {
        await PlanSuccessfullyAsync(await CreateCallAsync("First"), "B", "2027-03-01T12:00:00Z");
        var call = await CreateCallAsync("Second", draught: 8, length: 100);

        using var response = await PlanAsync(call, "B", "2027-03-01T12:00:00Z");

        await AssertProblemAsync(
            response,
            HttpStatusCode.UnprocessableEntity,
            "berth.length", "channel.depth", "berth.depth", "berth.occupied", "channel.busy");
        Assert.That(await CountAsync("calls WHERE status = 'Planned'"), Is.EqualTo(1));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(3));
    }

    [Test]
    public async Task Sees_a_transit_that_reaches_past_the_nearest_tide_point()
    {
        // Low water is at 12:45, between the start of the entry at 11:50 and the arrival at 12:50.
        await PlanSuccessfullyAsync(await CreateCallAsync(draught: 1), "B", "2027-03-01T12:50:00Z");
    }

    [Test]
    public async Task Checks_a_plan_in_the_order_400_404_409_422()
    {
        var call = await CreateCallAsync(length: 500);
        var id = (Guid)call["id"]!;

        using var unknownBerth = await PlanAsync(UnknownId, "Z", 9);
        using var unknownCall = await PlanAsync(UnknownId, "A", 9);
        using var stale = await PlanAsync(id, "A", 9);
        using var broken = await PlanAsync(id, "A", 1);

        await AssertProblemAsync(unknownBerth, HttpStatusCode.BadRequest);
        await AssertProblemAsync(unknownCall, HttpStatusCode.NotFound);
        await AssertProblemAsync(stale, HttpStatusCode.Conflict);
        await AssertProblemAsync(broken, HttpStatusCode.UnprocessableEntity, "berth.length");
    }

    [Test]
    public async Task Cancels_once_and_frees_the_place()
    {
        var planned = await PlanSuccessfullyAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");

        using var stale = await CancelAsync(planned, 1);
        using var cancelled = await CancelAsync(planned, 2);
        using var again = await CancelAsync(planned, 3);
        using var plan = await PlanAsync((Guid)planned["id"]!, "B", 3);

        await AssertProblemAsync(stale, HttpStatusCode.Conflict);
        Assert.That((string?)(await ReadAsync(cancelled))["status"], Is.EqualTo("Cancelled"));
        await AssertProblemAsync(again, HttpStatusCode.Conflict);
        await AssertProblemAsync(plan, HttpStatusCode.Conflict);
        await PlanSuccessfullyAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");
    }

    [Test]
    public async Task Writes_one_event_and_one_outbox_message_for_every_change()
    {
        var call = await CreateCallAsync();
        call = await PlanSuccessfullyAsync(call, "B", "2027-03-01T16:45:00Z");
        call = await PlanSuccessfullyAsync(call, "A", "2027-03-01T16:45:00Z");
        using var closure = await AddClosureAsync("2027-03-01T16:00:00Z", "2027-03-01T16:10:00Z", "Regatta");
        using var cancelled = await CancelAsync(call, 4);

        var history = await GetAsync($"/api/calls/{call["id"]}/history");

        Assert.That(Texts(history, "kind"), Is.EqualTo("Cancelled, ClosureAffected, Replanned, Planned, Created"));
        Assert.That((string?)history[0]!["at"], Is.EqualTo("2027-02-20T12:00:00Z"));
        Assert.That((string?)history[1]!["details"], Does.Contain("Regatta"));
        Assert.That((string?)history[3]!["details"], Does.Contain("Berth B").And.Contain("2027-03-01 16:45"));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(5));
    }

    [Test]
    public async Task Does_not_know_other_ids()
    {
        using var suggestion = await Client.GetAsync($"/api/calls/{UnknownId}/suggestion");
        using var history = await Client.GetAsync($"/api/calls/{UnknownId}/history");
        using var cancel = await Client.PostAsJsonAsync($"/api/calls/{UnknownId}/cancel", new { expectedRevision = 1 });

        await AssertProblemAsync(suggestion, HttpStatusCode.NotFound);
        await AssertProblemAsync(history, HttpStatusCode.NotFound);
        await AssertProblemAsync(cancel, HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Gives_competing_requests_for_one_place_to_one_ship_only()
    {
        var calls = new List<JsonNode>();
        for (var index = 0; index < 8; index++)
        {
            calls.Add(await CreateCallAsync($"Ship {index}"));
        }

        var responses = await Task.WhenAll(calls.Select(call => PlanAsync(call, "B", "2027-03-01T16:45:00Z")));

        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(7));
    }

    [Test]
    public async Task Gives_competing_changes_of_one_call_to_one_planner_only()
    {
        var call = await CreateCallAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(index => PlanAsync(call, "B", $"2027-03-01T16:{10 + index}:00Z")));

        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.Conflict), Is.EqualTo(7));
    }

    private Task<HttpResponseMessage> PostCallAsync(JsonObject changes)
    {
        var call = new JsonObject
        {
            ["vesselName"] = "Aurora",
            ["length"] = 80,
            ["draught"] = 6.4,
            ["needsShorePower"] = false,
            ["requestedArrival"] = "2027-03-01T10:00:00Z",
            ["stayMinutes"] = 180,
        };
        foreach (var (field, value) in changes)
        {
            call[field] = value?.DeepClone();
        }

        return Client.PostAsync("/api/calls", new StringContent(call.ToJsonString(), Encoding.UTF8, "application/json"));
    }

    private Task<HttpResponseMessage> PlanAsync(Guid id, string berth, int expectedRevision) =>
        Client.PutAsJsonAsync($"/api/calls/{id}/plan", new { berth, arrival = "2027-03-01T16:45:00Z", expectedRevision });

    private Task<HttpResponseMessage> CancelAsync(JsonNode call, int expectedRevision) =>
        Client.PostAsJsonAsync($"/api/calls/{call["id"]}/cancel", new { expectedRevision });
}

using System.Net;
using System.Text.Json;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTestBase
{
    [Test]
    public async Task A_new_call_waits_with_priority_1_and_revision_1()
    {
        var response = await Api.SendAsync(HttpMethod.Post, "/api/calls", new
        {
            vesselName = "Aurora",
            length = 80.5,
            draught = 6.4,
            needsShorePower = true,
            requestedArrival = "2027-03-01T12:00:00+02:00",
            stayMinutes = 180,
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var call = await HarbourApi.ReadAsync(response);
        Assert.Multiple(() =>
        {
            Assert.That(call.Text("requestedArrival"), Is.EqualTo("2027-03-01T10:00:00Z"));
            Assert.That(call.GetProperty("priority").GetInt32(), Is.EqualTo(1));
            Assert.That(call.Text("status"), Is.EqualTo("Waiting"));
            Assert.That(call.GetProperty("plannedBerth").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(call.GetProperty("length").GetDecimal(), Is.EqualTo(80.5m));
            Assert.That(call.Revision(), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task A_call_is_stored_as_it_was_answered()
    {
        var call = await Api.CreateCallAsync(requestedArrival: "2027-03-01T10:00:00.1234567Z");

        var board = await Api.GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z");

        Assert.That(board.GetProperty("calls")[0].GetRawText(), Is.EqualTo(call.GetRawText()));
    }

    [TestCase("vesselName", "\"\"")]
    [TestCase("vesselName", "null")]
    [TestCase("vesselName", "\"a\\u0000b\"")]
    [TestCase("vesselName", "\"\\ud800\"")]
    [TestCase("length", "0")]
    [TestCase("length", "\"80\"")]
    [TestCase("length", "1e400")]
    [TestCase("draught", "-1")]
    [TestCase("needsShorePower", "null")]
    [TestCase("requestedArrival", "\"tomorrow\"")]
    [TestCase("requestedArrival", "5")]
    [TestCase("stayMinutes", "29")]
    [TestCase("stayMinutes", "20161")]
    [TestCase("stayMinutes", "60.5")]
    [TestCase("priority", "0")]
    [TestCase("priority", "6")]
    [TestCase("priority", "null")]
    public async Task Invalid_input_is_refused(string field, string value)
    {
        var fields = new Dictionary<string, string>
        {
            ["vesselName"] = "\"Aurora\"",
            ["length"] = "80",
            ["draught"] = "6.4",
            ["needsShorePower"] = "false",
            ["requestedArrival"] = "\"2027-03-01T10:00:00Z\"",
            ["stayMinutes"] = "180",
            [field] = value,
        };
        var json = $"{{{string.Join(',', fields.Select(pair => $"\"{pair.Key}\":{pair.Value}"))}}}";

        await RefusedAsync(await Api.SendRawAsync(HttpMethod.Post, "/api/calls", json), HttpStatusCode.BadRequest);

        Assert.That(await Api.CountAsync("calls"), Is.Zero);
    }

    [TestCase("vesselName")]
    [TestCase("length")]
    [TestCase("draught")]
    [TestCase("needsShorePower")]
    [TestCase("requestedArrival")]
    [TestCase("stayMinutes")]
    public async Task A_missing_field_is_refused(string field)
    {
        var body = new Dictionary<string, object>
        {
            ["vesselName"] = "Aurora",
            ["length"] = 80,
            ["draught"] = 6.4,
            ["needsShorePower"] = false,
            ["requestedArrival"] = "2027-03-01T10:00:00Z",
            ["stayMinutes"] = 180,
        };
        body.Remove(field);

        await RefusedAsync(await Api.SendAsync(HttpMethod.Post, "/api/calls", body), HttpStatusCode.BadRequest);
    }

    [TestCase(180, "B", "2027-03-01T16:45:00Z")]
    [TestCase(300, null, null)]
    public async Task The_suggestion_is_the_first_slot_that_fits(int stayMinutes, string? berth, string? arrival)
    {
        var call = await Api.CreateCallAsync(stayMinutes: stayMinutes);

        var slot = (await Api.GetAsync($"/api/calls/{call.Id()}/suggestion")).GetProperty("slot");

        Assert.That(slot.ValueKind == JsonValueKind.Null ? null : slot.Text("berth"), Is.EqualTo(berth));
        Assert.That(slot.ValueKind == JsonValueKind.Null ? null : slot.Text("arrival"), Is.EqualTo(arrival));
    }

    [Test]
    public async Task Planning_saves_the_slot_with_its_event_and_message()
    {
        var call = await Api.CreateCallAsync();

        var planned = await HarbourApi.ReadAsync(await Api.PlanAsync(call, "B", "2027-03-01T17:45:00+01:00"));

        Assert.Multiple(() =>
        {
            Assert.That(planned.Text("status"), Is.EqualTo("Planned"));
            Assert.That(planned.Text("plannedBerth"), Is.EqualTo("B"));
            Assert.That(planned.Text("plannedArrival"), Is.EqualTo("2027-03-01T16:45:00Z"));
            Assert.That(planned.Revision(), Is.EqualTo(2));
        });
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(2));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(2));
    }

    [Test]
    public async Task A_plan_that_breaks_rules_names_all_of_them_and_changes_nothing()
    {
        var call = await Api.CreateCallAsync(length: 100, needsShorePower: true);

        var problem = await RefusedAsync(await Api.PlanAsync(call, "B", "2027-03-01T12:00:00Z"), HttpStatusCode.UnprocessableEntity);

        Assert.That(
            problem.GetProperty("violations").Joined(),
            Is.EqualTo("berth.length berth.power channel.depth berth.depth"));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(1));
    }

    [Test]
    public async Task A_plan_is_checked_in_the_order_400_404_409_422()
    {
        var call = await Api.CreateCallAsync();
        const string badTime = "2027-03-01T12:00:00Z";
        Task<HttpResponseMessage> Plan(string id, string berth, int expectedRevision) => Api.SendAsync(
            HttpMethod.Put, $"/api/calls/{id}/plan", new { berth, arrival = badTime, expectedRevision });

        await RefusedAsync(await Plan(Guid.NewGuid().ToString(), "Z", 9), HttpStatusCode.BadRequest);
        await RefusedAsync(await Plan(Guid.NewGuid().ToString(), "B", 9), HttpStatusCode.NotFound);
        await RefusedAsync(await Plan(call.Id(), "B", 9), HttpStatusCode.Conflict);
        await RefusedAsync(await Plan(call.Id(), "B", 1), HttpStatusCode.UnprocessableEntity);
    }

    [Test]
    public async Task A_cancelled_call_can_not_be_planned_or_cancelled_again()
    {
        var call = await Api.CreateCallAsync();
        var path = $"/api/calls/{call.Id()}/cancel";

        var cancelled = await HarbourApi.ReadAsync(await Api.SendAsync(HttpMethod.Post, path, new { expectedRevision = 1 }));

        Assert.That(cancelled.Text("status"), Is.EqualTo("Cancelled"));
        await RefusedAsync(await Api.PlanAsync(cancelled, "B", "2027-03-01T16:45:00Z"), HttpStatusCode.Conflict);
        await RefusedAsync(await Api.SendAsync(HttpMethod.Post, path, new { expectedRevision = 2 }), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task A_stale_revision_does_not_cancel()
    {
        var call = await Api.CreateCallAsync();
        await HarbourApi.ReadAsync(await Api.PlanAsync(call, "B", "2027-03-01T16:45:00Z"));

        var response = await Api.SendAsync(HttpMethod.Post, $"/api/calls/{call.Id()}/cancel", new { expectedRevision = 1 });

        await RefusedAsync(response, HttpStatusCode.Conflict);
    }

    [Test]
    public async Task The_history_lists_every_change_newest_first()
    {
        var call = await Api.CreateCallAsync();
        var planned = await HarbourApi.ReadAsync(await Api.PlanAsync(call, "B", "2027-03-01T16:45:00Z"));
        var moved = await HarbourApi.ReadAsync(await Api.PlanAsync(planned, "A", "2027-03-01T16:50:00Z"));
        await Api.SendAsync(HttpMethod.Post, $"/api/calls/{call.Id()}/cancel", new { expectedRevision = moved.Revision() });

        var history = await Api.GetAsync($"/api/calls/{call.Id()}/history");

        Assert.That(history.Joined("kind"), Is.EqualTo("Cancelled Replanned Planned Created"));
        Assert.That(history[2].Text("details"), Does.Contain("Berth B").And.Contain("2027-03-01 16:45"));
    }

    [TestCase("suggestion")]
    [TestCase("history")]
    public async Task An_unknown_call_is_not_found(string part) =>
        await RefusedAsync(await Api.SendAsync(HttpMethod.Get, $"/api/calls/{Guid.NewGuid()}/{part}"), HttpStatusCode.NotFound);

    [Test]
    public async Task Of_many_plans_for_one_slot_exactly_one_is_saved()
    {
        var calls = new List<JsonElement>();
        for (var i = 0; i < 8; i++)
        {
            calls.Add(await Api.CreateCallAsync($"Ship {i}"));
        }

        var responses = await Task.WhenAll(calls.Select(call => Api.PlanAsync(call, "B", "2027-03-01T16:45:00Z")));

        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(7));
    }
}

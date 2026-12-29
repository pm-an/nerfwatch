using System.Net;
using System.Text.Json;

namespace SlackWater.Api.Tests;

/// <summary>The board, closures and what holds for the API as a whole.</summary>
public sealed class HarbourTests : ApiTestBase
{
    private const string TwoDays = "/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z";

    [Test]
    public async Task An_empty_database_starts_with_the_seed()
    {
        var board = await Api.GetAsync("/api/board?from=2027-02-20T00:00:00Z&to=2027-03-10T00:00:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(board.GetProperty("berths").Joined("code"), Is.EqualTo("A B C"));
            Assert.That(board.GetProperty("tides").GetArrayLength(), Is.EqualTo(13));
            Assert.That(board.GetProperty("rules")[0].GetRawText(), Does.Contain("\"turnaroundMinutes\":30,\"transitMinutes\":60"));
        });
    }

    [Test]
    public async Task The_board_has_the_tide_points_in_the_period_and_one_on_each_side()
    {
        var board = await Api.GetAsync("/api/board?from=2027-03-01T06:30:00Z&to=2027-03-01T18:55:00Z");

        Assert.That(board.GetProperty("tides").Joined("at"), Is.EqualTo("2027-03-01T00:20:00Z 2027-03-01T06:30:00Z 2027-03-01T12:45:00Z 2027-03-01T18:55:00Z"));
    }

    [TestCase("2027-03-01T20:45:00Z", "2027-03-02T00:00:00Z", 0)]
    [TestCase("2027-03-01T20:44:00Z", "2027-03-02T00:00:00Z", 1)]
    [TestCase("2027-03-01T12:00:00Z", "2027-03-01T15:45:00Z", 0)]
    [TestCase("2027-03-01T12:00:00Z", "2027-03-01T15:46:00Z", 1)]
    public async Task A_planned_call_is_on_the_board_while_its_visit_with_transits_overlaps(string from, string to, int expected)
    {
        var call = await Api.CreateCallAsync();
        await HarbourApi.ReadAsync(await Api.PlanAsync(call, "B", "2027-03-01T16:45:00Z"));

        var board = await Api.GetAsync($"/api/board?from={from}&to={to}");

        Assert.That(board.GetProperty("calls").GetArrayLength(), Is.EqualTo(expected));
    }

    [Test]
    public async Task Waiting_calls_are_on_every_board_and_cancelled_ones_on_none()
    {
        await Api.CreateCallAsync("Waits");
        var cancelled = await Api.CreateCallAsync("Gone");
        await Api.SendAsync(HttpMethod.Post, $"/api/calls/{cancelled.Id()}/cancel", new { expectedRevision = 1 });

        var board = await Api.GetAsync("/api/board?from=2030-01-01T00:00:00Z&to=2030-01-02T00:00:00Z");

        Assert.That(board.GetProperty("calls").Joined("vesselName"), Is.EqualTo("Waits"));
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-02T00:00:00Z&to=2027-03-02T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-01T00:01:00Z")]
    [TestCase("?from=yesterday&to=2027-04-01T00:01:00Z")]
    public async Task A_wrong_period_is_refused(string query) =>
        await RefusedAsync(await Api.SendAsync(HttpMethod.Get, $"/api/board{query}"), HttpStatusCode.BadRequest);

    [Test]
    public async Task A_closure_sends_only_the_calls_whose_transit_it_overlaps_back_to_replan()
    {
        var hit = await PlanAsync("Hit", "B", "2027-03-01T16:45:00Z", 60);
        var berthed = await PlanAsync("Berthed", "A", "2027-03-01T06:00:00Z", 780);

        var answer = await HarbourApi.ReadAsync(await Api.SendAsync(
            HttpMethod.Post, "/api/closures", new { from = "2027-03-01T16:44:00Z", to = "2027-03-01T17:30:00Z", reason = "Dredging" }));

        var affected = answer.GetProperty("affectedCalls");
        Assert.Multiple(() =>
        {
            Assert.That(affected.Joined("id"), Is.EqualTo(hit.Id()), berthed.GetRawText());
            Assert.That(affected[0].Text("status"), Is.EqualTo("NeedsReplan"));
            Assert.That(affected[0].Text("plannedBerth"), Is.EqualTo("B"));
            Assert.That(affected[0].Revision(), Is.EqualTo(3));
        });
        var history = await Api.GetAsync($"/api/calls/{hit.Id()}/history");
        Assert.That(history.Joined("kind"), Is.EqualTo("ClosureAffected Planned Created"));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(5));

        await PlanAsync("Takes the slot", "B", "2027-03-01T18:30:00Z", 120);
        var board = await Api.GetAsync(TwoDays);
        Assert.That(board.GetProperty("closures").Joined("reason"), Is.EqualTo("Dredging"));
    }

    [TestCase("2027-03-01T12:00:00Z", "2027-03-01T12:00:00Z", "Dredging")]
    [TestCase("2027-03-01T12:00:00Z", "2027-03-01T13:00:00Z", " ")]
    public async Task An_invalid_closure_is_refused(string from, string to, string reason) => await RefusedAsync(
        await Api.SendAsync(HttpMethod.Post, "/api/closures", new { from, to, reason }), HttpStatusCode.BadRequest);

    [Test]
    public async Task Extreme_calls_and_closures_do_not_stop_the_others()
    {
        var normal = await Api.CreateCallAsync();
        await Api.CreateCallAsync("Last", "9999-12-31T23:59:59.9999999Z", 20160, 1e27m, 1e27m);
        await Api.CreateCallAsync("First", "0001-01-01T00:00:00Z", 20160);
        await Api.CreateCallAsync("Odd", "2027-03-01T10:00:01.5Z");
        await HarbourApi.ReadAsync(await Api.SendAsync(
            HttpMethod.Post, "/api/closures", new { from = "0001-01-01T00:00:00Z", to = "2027-02-01T00:00:00Z", reason = "Long" }));

        var calls = (await Api.GetAsync(TwoDays)).GetProperty("calls");
        Assert.That(calls.GetArrayLength(), Is.EqualTo(4));
        foreach (var id in calls.Texts("id"))
        {
            await Api.GetAsync($"/api/calls/{id}/suggestion");
        }

        var plan = await Api.GetAsync("/api/day-plan");
        Assert.That(plan.GetProperty("stays").Texts("callId"), Does.Contain(normal.Id()));
        Assert.That(plan.GetProperty("leftOut").GetArrayLength(), Is.EqualTo(2));
        await Api.GetAsync("/api/board?from=0001-01-01T00:00:00Z&to=0001-01-02T00:00:00Z");
        await RefusedAsync(await Api.PlanAsync(normal, "B", "9999-12-31T23:59:59Z"), HttpStatusCode.UnprocessableEntity);
        await RefusedAsync(await Api.PlanAsync(normal, "B", "0001-01-01T00:00:00Z"), HttpStatusCode.UnprocessableEntity);
    }

    [TestCase("GET", "/nowhere", null, HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/1/history", null, HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/board", null, HttpStatusCode.MethodNotAllowed)]
    [TestCase("POST", "/api/calls", "{", HttpStatusCode.BadRequest)]
    [TestCase("POST", "/api/calls", "null", HttpStatusCode.BadRequest)]
    [TestCase("POST", "/api/calls", "", HttpStatusCode.BadRequest)]
    [TestCase("PUT", "/api/day-plan", "{\"stays\":[null]}", HttpStatusCode.BadRequest)]
    public async Task Every_refusal_is_a_problem_document(string method, string path, string? body, HttpStatusCode expected)
    {
        foreach (var accepted in new[] { "*/*", "text/plain", "application/xml" })
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            request.Headers.Add("Accept", accepted);
            request.Content = body is null ? null : new StringContent(body, null, "application/json");
            await RefusedAsync(await Api.Client.SendAsync(request), expected);
        }
    }

    [Test]
    public async Task A_body_that_is_not_json_is_refused_with_a_problem_document()
    {
        using var body = new StringContent("vesselName=Aurora", null, "text/plain");

        await RefusedAsync(await Api.Client.PostAsync("/api/calls", body), HttpStatusCode.UnsupportedMediaType);
    }

    [Test]
    public async Task The_api_is_healthy_while_the_database_answers() =>
        Assert.That((await Api.SendAsync(HttpMethod.Get, "/health")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

    private async Task<JsonElement> PlanAsync(string vesselName, string berth, string arrival, int stayMinutes)
    {
        var call = await Api.CreateCallAsync(vesselName, stayMinutes: stayMinutes);
        return await HarbourApi.ReadAsync(await Api.PlanAsync(call, berth, arrival));
    }
}

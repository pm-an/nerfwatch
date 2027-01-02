using System.Text.Json.Nodes;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTest
{
    [Test]
    public async Task A_new_database_starts_with_the_seed()
    {
        var board = await ReadAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(board["berths"]!.AsArray().Select(berth => (string)berth!["code"]!), Is.EqualTo((string[])["A", "B", "C"]));
            Assert.That((int)board["rules"]![0]!["transitMinutes"]!, Is.EqualTo(60));
            Assert.That((string)board["tides"]![0]!["at"]!, Is.EqualTo("2027-03-01T00:20:00Z"));
            // Eight points in the two days and the next one; there is none before.
            Assert.That(board["tides"]!.AsArray(), Has.Count.EqualTo(9));
        });
    }

    [Test]
    public async Task A_call_is_suggested_planned_and_remembered()
    {
        var call = await CreateCallAsync(requested: "2027-03-01T11:00:00+01:00");
        var suggestion = await ReadAsync($"/api/calls/{Id(call)}/suggestion");
        using var planned = await PlanAsync(call, "B", "2027-03-01T16:45:00Z");
        var saved = await BodyAsync(planned);
        var history = (await ReadAsync($"/api/calls/{Id(call)}/history")).AsArray();

        Assert.Multiple(() =>
        {
            Assert.That((string)call["requestedArrival"]!, Is.EqualTo("2027-03-01T10:00:00Z"));
            Assert.That((string)suggestion["slot"]!["berth"]!, Is.EqualTo("B"));
            Assert.That((string)suggestion["slot"]!["arrival"]!, Is.EqualTo("2027-03-01T16:45:00Z"));
            Assert.That((string)saved["status"]!, Is.EqualTo("Planned"));
            Assert.That((int)saved["revision"]!, Is.EqualTo(2));
            Assert.That(history.Select(entry => (string)entry!["kind"]!), Is.EqualTo((string[])["Planned", "Created"]));
        });
        Assert.That(await ScalarAsync("SELECT count(*) FROM call_events"), Is.EqualTo(2));
        Assert.That(await ScalarAsync("SELECT count(*) FROM outbox_messages"), Is.EqualTo(2));
    }

    [Test]
    public async Task Planning_again_is_recorded_as_a_replan()
    {
        var call = await CreateCallAsync();
        using var first = await PlanAsync(call, "B", "2027-03-01T16:45:00Z");
        using var second = await PlanAsync(call, "A", "2027-03-01T17:00:00Z", revision: 2);

        var history = await ReadAsync($"/api/calls/{Id(call)}/history");

        Assert.That((string)history[0]!["kind"]!, Is.EqualTo("Replanned"));
    }

    [Test]
    public async Task A_plan_that_breaks_rules_names_all_of_them_and_changes_nothing()
    {
        var call = await CreateCallAsync(length: 100);

        using var response = await PlanAsync(call, "B", "2027-03-01T11:00:00Z");
        var problem = await BodyAsync(response);

        Assert.Multiple(() =>
        {
            Assert.That((int)response.StatusCode, Is.EqualTo(422));
            Assert.That(response.Content.Headers.ContentType!.MediaType, Is.EqualTo("application/problem+json"));
            Assert.That(
                problem["violations"]!.AsArray().Select(code => (string)code!),
                Is.EquivalentTo((string[])["berth.length", "channel.depth", "berth.depth"]));
        });
        Assert.That(await ScalarAsync("SELECT count(*) FROM call_events"), Is.EqualTo(1));
    }

    [Test]
    public async Task The_checks_of_a_plan_run_in_order()
    {
        var call = await CreateCallAsync();
        var unknown = JsonNode.Parse($$"""{"id":"{{Guid.NewGuid()}}"}""")!;

        using var badBerth = await PlanAsync(unknown, "Z", "2027-03-01T11:00:00Z");
        using var missing = await PlanAsync(unknown, "B", "2027-03-01T11:00:00Z");
        using var stale = await PlanAsync(call, "B", "2027-03-01T11:00:00Z", revision: 7);

        Assert.That(
            new[] { badBerth, missing, stale }.Select(response => (int)response.StatusCode),
            Is.EqualTo((int[])[400, 404, 409]));
    }

    [Test]
    public async Task A_cancelled_call_cannot_be_planned_or_cancelled_again()
    {
        var call = await CreateCallAsync();
        using var cancelled = await SendAsync(HttpMethod.Post, $"/api/calls/{Id(call)}/cancel", new { expectedRevision = 1 });
        using var planned = await PlanAsync(call, "B", "2027-03-01T16:45:00Z", revision: 2);
        using var again = await SendAsync(HttpMethod.Post, $"/api/calls/{Id(call)}/cancel", new { expectedRevision = 2 });
        var board = await ReadAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z");

        Assert.That(
            new[] { cancelled, planned, again }.Select(response => (int)response.StatusCode),
            Is.EqualTo((int[])[200, 409, 409]));
        Assert.That(board["calls"]!.AsArray(), Is.Empty);
    }

    [Test]
    public async Task Only_one_of_two_competing_plans_succeeds()
    {
        for (var day = 1; day <= 3; day++)
        {
            var requested = $"2027-03-0{day}T10:00:00Z";
            var first = await CreateCallAsync("First", requested);
            var second = await CreateCallAsync("Second", requested);
            var slot = (await ReadAsync($"/api/calls/{Id(first)}/suggestion"))["slot"]!;
            var (berth, arrival) = ((string)slot["berth"]!, (string)slot["arrival"]!);

            var answers = await Task.WhenAll(PlanAsync(first, berth, arrival), PlanAsync(second, berth, arrival));

            Assert.That(answers.Select(answer => (int)answer.StatusCode), Is.EquivalentTo((int[])[200, 422]));
        }
    }

    [Test]
    public async Task The_board_holds_the_planned_calls_whose_visit_touches_the_period()
    {
        var call = await CreateCallAsync();
        using var planned = await PlanAsync(call, "B", "2027-03-01T16:45:00Z");

        // The visit with its transits runs from 15:45 to 20:45.
        var touching = await ReadAsync("/api/board?from=2027-03-01T20:40:00Z&to=2027-03-02T20:00:00Z");
        var after = await ReadAsync("/api/board?from=2027-03-01T20:45:00Z&to=2027-03-02T20:00:00Z");
        var before = await ReadAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-01T15:45:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(touching["calls"]!.AsArray(), Has.Count.EqualTo(1));
            Assert.That(after["calls"]!.AsArray(), Is.Empty);
            Assert.That(before["calls"]!.AsArray(), Is.Empty);
        });
    }

    [Test]
    public async Task A_closure_sends_the_calls_whose_transit_it_overlaps_back_to_be_planned()
    {
        var hit = await CreateCallAsync("Hit");
        using var planned = await PlanAsync(hit, "B", "2027-03-01T16:45:00Z");

        // It starts during the outbound transit, 19:45 to 20:45.
        using var response = await SendAsync(HttpMethod.Post, "/api/closures",
            new { from = "2027-03-01T20:00:00Z", to = "2027-03-01T22:00:00Z", reason = "Dredging" });
        var closure = await BodyAsync(response);
        using var during = await SendAsync(HttpMethod.Post, "/api/closures",
            new { from = "2027-03-01T17:00:00Z", to = "2027-03-01T18:00:00Z", reason = "Only during the stay" });
        var history = await ReadAsync($"/api/calls/{Id(hit)}/history");

        var affected = closure["affectedCalls"]!.AsArray();
        Assert.Multiple(() =>
        {
            Assert.That((int)response.StatusCode, Is.EqualTo(201));
            Assert.That((string)affected.Single()!["status"]!, Is.EqualTo("NeedsReplan"));
            Assert.That((string)affected.Single()!["plannedBerth"]!, Is.EqualTo("B"));
            Assert.That((string)history[0]!["kind"]!, Is.EqualTo("ClosureAffected"));
        });
        Assert.That((await BodyAsync(during))["affectedCalls"]!.AsArray(), Is.Empty);
    }
}

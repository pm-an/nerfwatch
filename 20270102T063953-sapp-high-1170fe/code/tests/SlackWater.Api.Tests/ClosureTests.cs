using System.Net;

namespace SlackWater.Api.Tests;

public sealed class ClosureTests : ApiTest
{
    // The ship comes in from 15:45 to 16:45 and leaves from 19:45 to 20:45.
    [TestCase("2027-03-01T15:00:00Z", "2027-03-01T15:45:00Z", false)]
    [TestCase("2027-03-01T15:00:00Z", "2027-03-01T15:46:00Z", true)]
    [TestCase("2027-03-01T16:45:00Z", "2027-03-01T19:45:00Z", false)]
    [TestCase("2027-03-01T20:44:00Z", "2027-03-01T22:00:00Z", true)]
    [TestCase("2027-03-01T20:45:00Z", "2027-03-01T22:00:00Z", false)]
    public async Task Sends_ships_back_whose_transit_it_overlaps(string from, string to, bool isAffected)
    {
        await PlanSuccessfullyAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");

        using var response = await AddClosureAsync(from, to);
        var affected = (await ReadAsync(response))["affectedCalls"]!.AsArray();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(affected, Has.Count.EqualTo(isAffected ? 1 : 0));
    }

    [Test]
    public async Task Keeps_the_lost_place_for_reference_but_gives_it_to_others()
    {
        await PlanSuccessfullyAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");
        using var response = await AddClosureAsync("2027-03-01T20:30:00Z", "2027-03-01T21:00:00Z");
        var answer = await ReadAsync(response);
        var lost = answer["affectedCalls"]!.AsArray().Single()!;

        Assert.That((string?)answer["closure"]!["reason"], Is.EqualTo("Dredging"));
        Assert.That((string?)lost["status"], Is.EqualTo("NeedsReplan"));
        Assert.That((string?)lost["plannedBerth"], Is.EqualTo("B"));
        Assert.That((string?)lost["plannedArrival"], Is.EqualTo("2027-03-01T16:45:00Z"));
        Assert.That((int?)lost["revision"], Is.EqualTo(3));
        await PlanSuccessfullyAsync(await CreateCallAsync(stayMinutes: 120), "B", "2027-03-01T16:45:00Z");
    }

    [Test]
    public async Task Refuses_a_plan_through_a_closure()
    {
        using var closure = await AddClosureAsync("2027-03-01T16:00:00Z", "2027-03-01T16:30:00Z");

        using var response = await PlanAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");

        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "harbour.closed");
    }

    [Test]
    public async Task Leaves_no_ship_planned_through_a_closure_that_was_added_at_the_same_time()
    {
        var call = await CreateCallAsync();

        await Task.WhenAll(
            PlanAsync(call, "B", "2027-03-01T16:45:00Z"),
            AddClosureAsync("2027-03-01T16:00:00Z", "2027-03-01T16:30:00Z"));

        Assert.That(await CountAsync("calls WHERE status = 'Planned'"), Is.Zero);
    }

    [TestCase("2027-03-01T16:00:00Z", "2027-03-01T16:00:00Z", 10)]
    [TestCase("2027-03-01T16:00:00Z", "2027-03-01T15:00:00Z", 10)]
    [TestCase("2027-03-01T16:00:00Z", "2027-03-01T17:00:00Z", 0)]
    [TestCase("2027-03-01T16:00:00Z", "2027-03-01T17:00:00Z", 201)]
    public async Task Refuses_invalid_input(string from, string to, int reasonLength)
    {
        using var response = await AddClosureAsync(from, to, new string('x', reasonLength));

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.That(await CountAsync("closures"), Is.Zero);
    }

    [Test]
    public async Task Goes_on_serving_others_with_a_closure_and_calls_at_the_ends_of_time()
    {
        var call = await CreateCallAsync();
        await CreateCallAsync("Too late", requestedArrival: "9999-12-31T23:59:59.9999999Z", stayMinutes: 20160, draught: 7e28, length: 7e28);
        await CreateCallAsync("Too early", requestedArrival: "0001-01-01T00:00:00Z", stayMinutes: 20160);
        using var closure = await AddClosureAsync("0001-01-01T00:00:00Z", "2027-03-01T15:00:00Z");

        var board = await GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z");
        var suggestion = await GetAsync($"/api/calls/{call["id"]}/suggestion");
        var dayPlan = await GetAsync("/api/day-plan");

        Assert.That(board["calls"]!.AsArray(), Has.Count.EqualTo(3));
        Assert.That((string?)suggestion["slot"]!["arrival"], Is.EqualTo("2027-03-01T16:00:00Z"));
        Assert.That(Texts(dayPlan["stays"], "callId"), Is.EqualTo($"{call["id"]}"));
    }
}

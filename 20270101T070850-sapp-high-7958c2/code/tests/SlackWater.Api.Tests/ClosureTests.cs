using System.Net;

namespace SlackWater.Api.Tests;

public class ClosureTests : ApiTest
{
    [Test]
    public async Task Closure_takes_the_plan_from_calls_whose_transit_it_overlaps()
    {
        var hit = await CreateAsync(NewCall("Hit"));
        await PlanAsync(hit, "A", "2027-03-01T08:00:00Z");
        var atBerth = await CreateAsync(NewCall("At berth", stayMinutes: 600));
        await PlanAsync(atBerth, "C", "2027-03-01T06:00:00Z");

        var answer = await AddClosureAsync("2027-03-01T07:59:00Z", "2027-03-01T09:00:00Z");

        var affected = answer.GetProperty("affectedCalls");
        Assert.Multiple(() =>
        {
            Assert.That(affected.GetArrayLength(), Is.EqualTo(1));
            Assert.That(affected[0].GetProperty("id").GetGuid(), Is.EqualTo(hit));
            Assert.That(affected[0].GetProperty("status").GetString(), Is.EqualTo("NeedsReplan"));
            Assert.That(affected[0].GetProperty("plannedBerth").GetString(), Is.EqualTo("A"));
            Assert.That(affected[0].GetProperty("revision").GetInt32(), Is.EqualTo(3));
            Assert.That(answer.GetProperty("closure").GetProperty("from").GetString(), Is.EqualTo("2027-03-01T07:59:00Z"));
        });
    }

    [Test]
    public async Task Call_without_its_plan_no_longer_blocks_others()
    {
        var hit = await CreateAsync(NewCall());
        await PlanAsync(hit, "A", "2027-03-01T08:00:00Z");
        await AddClosureAsync("2027-03-01T07:00:00Z", "2027-03-01T07:10:00Z");
        var other = await CreateAsync(NewCall());

        await PlanAsync(other, "A", "2027-03-01T08:30:00Z");
        var problem = await PlanAsync(hit, "C", "2027-03-01T08:00:00Z", revision: 3, HttpStatusCode.UnprocessableEntity);

        AssertViolations(problem, "channel.busy", "harbour.closed");
    }

    [Test]
    public async Task Invalid_closure_is_a_400()
    {
        await AddClosureAsync("2027-03-01T08:00:00Z", "2027-03-01T08:00:00Z", HttpStatusCode.BadRequest);
        foreach (var reason in new[] { string.Empty, new string('x', 201), "a\0b" })
        {
            await SendAsync(HttpMethod.Post, "/api/closures", new { from = "2027-03-01T08:00:00Z", to = "2027-03-01T09:00:00Z", reason }, HttpStatusCode.BadRequest);
        }
    }

    [Test]
    public async Task Extreme_calls_and_closures_do_not_stop_the_others()
    {
        await CreateAsync(NewCall("First", requestedArrival: "0001-01-01T00:00:00Z", stayMinutes: 20160));
        var last = await CreateAsync(NewCall("Last", requestedArrival: "9999-12-31T23:59:59.9999999Z", stayMinutes: 20160));
        await CreateAsync(NewCall("Giant", length: 79228162514264337593543950335m, draught: 79228162514264337593543950335m));
        var normal = await CreateAsync(NewCall());
        await AddClosureAsync("0001-01-01T00:00:00Z", "0001-01-02T00:00:00Z");
        await AddClosureAsync("9999-12-31T00:00:00Z", "9999-12-31T23:59:59.9999999Z");

        var board = await GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z");
        var suggestion = await GetAsync($"/api/calls/{normal}/suggestion");
        var noSlot = await GetAsync($"/api/calls/{last}/suggestion");
        var dayPlan = await GetAsync("/api/day-plan");

        Assert.Multiple(() =>
        {
            Assert.That(board.GetProperty("calls").GetArrayLength(), Is.EqualTo(4));
            Assert.That(suggestion.GetProperty("slot").GetProperty("arrival").GetString(), Is.EqualTo("2027-03-01T08:00:00Z"));
            Assert.That(noSlot.GetProperty("slot").ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Null));
            Assert.That(dayPlan.GetProperty("stays").GetArrayLength(), Is.EqualTo(1));
            Assert.That(dayPlan.GetProperty("leftOut").GetArrayLength(), Is.EqualTo(3));
        });
    }
}

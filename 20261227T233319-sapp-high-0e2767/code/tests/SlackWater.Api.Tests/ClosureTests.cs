using System.Net;
using System.Net.Http.Json;

namespace SlackWater.Api.Tests;

public sealed class ClosureTests : ApiTests
{
    [Test]
    public async Task A_closure_sends_ships_back_whose_transit_it_overlaps()
    {
        var hit = await PlanAsync(await CreateSmallAsync("2027-03-01T06:00:00Z"), "B", "2027-03-01T06:00:00Z");
        var atBerth = await PlanAsync(await CreateSmallAsync("2027-03-01T04:00:00Z", stayMinutes: 600), "C", "2027-03-01T04:00:00Z");

        var answer = await ReadAsync(
            await PostClosureAsync("2027-03-01T07:59:00Z", "2027-03-01T09:00:00Z", "Dredging"),
            HttpStatusCode.Created);

        var affected = answer.GetProperty("affectedCalls").EnumerateArray().Single();
        Assert.That(Text(answer.GetProperty("closure"), "reason"), Is.EqualTo("Dredging"));
        Assert.That(IdOf(affected), Is.EqualTo(IdOf(hit)));
        Assert.That(Text(affected, "status"), Is.EqualTo("NeedsReplan"));
        Assert.That(Text(affected, "plannedBerth"), Is.EqualTo("B"));
        Assert.That(Text(affected, "plannedArrival"), Is.EqualTo("2027-03-01T06:00:00Z"));
        Assert.That(Text(affected, "revision"), Is.EqualTo("3"));
        Assert.That(await GetKindsAsync(hit), Is.EqualTo("ClosureAffected, Planned, Created"));
        Assert.That(await GetKindsAsync(atBerth), Is.EqualTo("Planned, Created"));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(5));
    }

    [Test]
    public async Task A_closure_that_ends_when_the_transit_starts_hurts_nobody()
    {
        await PlanAsync(await CreateSmallAsync("2027-03-01T06:00:00Z"), "B", "2027-03-01T06:00:00Z");

        var answer = await ReadAsync(
            await PostClosureAsync("2027-03-01T03:00:00Z", "2027-03-01T05:00:00Z", "Dredging"),
            HttpStatusCode.Created);

        Assert.That(answer.GetProperty("affectedCalls").GetArrayLength(), Is.Zero);
    }

    [Test]
    public async Task A_ship_that_needs_a_new_plan_blocks_nobody_and_can_be_planned_again()
    {
        var first = await PlanAsync(await CreateSmallAsync("2027-03-01T06:00:00Z"), "B", "2027-03-01T06:00:00Z");
        await PostClosureAsync("2027-03-01T05:00:00Z", "2027-03-01T05:10:00Z", "Dredging");
        await PlanAsync(await CreateSmallAsync("2027-03-01T06:10:00Z"), "B", "2027-03-01T06:10:00Z");

        var refused = await PutPlanAsync(first, "A", "2027-03-01T10:10:00Z");
        var retried = await Client.PutAsJsonAsync(
            $"/api/calls/{IdOf(first)}/plan",
            new { berth = "A", arrival = "2027-03-01T10:10:00Z", expectedRevision = 3 });

        await ReadProblemAsync(refused, HttpStatusCode.Conflict);
        await ReadAsync(retried, HttpStatusCode.OK);
        Assert.That(await GetKindsAsync(first), Does.StartWith("Replanned"));
    }

    [TestCase("2027-03-01T05:00:00Z", "2027-03-01T05:00:00Z", "Dredging")]
    [TestCase("2027-03-01T06:00:00Z", "2027-03-01T05:00:00Z", "Dredging")]
    [TestCase("2027-03-01T05:00:00Z", "2027-03-01T06:00:00Z", "")]
    [TestCase("0001-01-01T00:00:00Z", "9999-12-31T23:59:59Z", "Dredging")]
    public async Task Invalid_input_is_refused(string from, string to, string reason)
    {
        await ReadProblemAsync(await PostClosureAsync(from, to, reason), HttpStatusCode.BadRequest);

        Assert.That(await CountAsync("closures"), Is.Zero);
    }

    [Test]
    public async Task The_longest_possible_closure_does_not_stop_the_others()
    {
        await ReadAsync(await PostClosureAsync("0002-01-01T00:00:00Z", "9998-12-31T00:00:00Z", "Forever"), HttpStatusCode.Created);
        var call = await CreateSmallAsync("2027-03-01T06:00:00Z");

        Assert.That(Text(await GetAsync($"/api/calls/{IdOf(call)}/suggestion"), "slot"), Is.Empty);
        Assert.That((await GetAsync("/api/day-plan")).GetProperty("leftOut").GetArrayLength(), Is.EqualTo(1));
    }

    private Task<HttpResponseMessage> PostClosureAsync(string from, string to, string reason) =>
        Client.PostAsJsonAsync("/api/closures", new { from, to, reason });
}

using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class ClosureTests : HarbourFixture
{
    [Test]
    public async Task A_closure_sends_the_ships_that_move_in_it_back_to_planning()
    {
        var hit = await CreateCallAsync(NewCall("Hit"));
        var alongside = await CreateCallAsync(NewCall("Alongside", stayMinutes: 1200));
        await PlanAsync(hit, "A", "2027-03-01T10:00:00Z");
        await PlanAsync(alongside, "C", "2027-03-01T08:00:00Z");

        var answer = await CloseAsync("2027-03-01T09:30:00Z", "2027-03-01T10:00:00Z");

        var affected = answer["affectedCalls"]!.AsArray().Single()!;
        Assert.That(
            (Text(affected, "vesselName"), Text(affected, "status"), Text(affected, "plannedBerth"), Text(affected, "plannedArrival")),
            Is.EqualTo(("Hit", "NeedsReplan", "A", "2027-03-01T10:00:00Z")));
        Assert.That(await HistoryAsync(hit), Is.EqualTo(new[] { "ClosureAffected", "Planned", "Created" }));
        Assert.That(await HistoryAsync(alongside), Is.EqualTo(new[] { "Planned", "Created" }));
    }

    [Test]
    public async Task A_ship_that_lost_its_plan_no_longer_blocks_others()
    {
        await PlanAsync(await CreateCallAsync(), "A", "2027-03-01T10:00:00Z");
        await CloseAsync("2027-03-01T09:00:00Z", "2027-03-01T09:30:00Z");

        await PlanAsync(await CreateCallAsync(), "A", "2027-03-01T10:30:00Z");
    }

    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T10:00:00Z", 5)]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T09:00:00Z", 5)]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T11:00:00Z", 0)]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T11:00:00Z", 201)]
    public async Task A_closure_needs_a_period_and_a_reason(string from, string to, int reasonLength)
    {
        var closure = new JsonObject { ["from"] = from, ["to"] = to, ["reason"] = new string('x', reasonLength) };

        await SendForAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "/api/closures", closure);
    }
}

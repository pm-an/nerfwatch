using System.Net;
using System.Text.Json;
using static SlackWater.Api.Tests.HarbourApi;
using static SlackWater.Api.Tests.Lists;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiTest
{
    [Test]
    public async Task A_proposal_places_all_open_calls_and_saves_nothing()
    {
        await Api.PlannedCallAsync("Fixed", "A", MorningArrival);
        var first = await Api.CreateCallAsync(Ship("Alba", changes: ("priority", 3)));
        var second = await Api.CreateCallAsync(Ship("Brita", changes: ("priority", 2)));
        var tooLong = await Api.CreateCallAsync(Ship("Cargo", changes: ("length", 500)));

        var proposal = await Api.GetAsync("/api/day-plan");

        // The channel is taken from 07:00 to 08:00 and from 11:00 to 12:00, so the first two ships follow an hour apart.
        Assert.That(proposal.Texts("stays", "callId"), InOrder(first.Id(), second.Id()));
        Assert.That(proposal.Texts("leftOut"), InOrder(tooLong.Id()));
        Assert.That(proposal.Number("cost"), Is.EqualTo((3 * 60) + (2 * 120) + 4320));
        Assert.That(proposal.GetProperty("stays")[0].Number("expectedRevision"), Is.EqualTo(1));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(5));
    }

    [Test]
    public async Task A_proposal_can_be_saved_as_it_is()
    {
        await Api.CreateCallAsync(Ship("Alba"));
        await Api.CreateCallAsync(Ship("Brita"));
        var stays = (await Api.GetAsync("/api/day-plan")).GetProperty("stays");

        var saved = await ReadAsync(await Api.SaveDayPlanAsync([.. stays.EnumerateArray().Reverse().Cast<object?>()]));

        Assert.That(saved.Texts("calls", "id"), Is.EqualTo(stays.EnumerateArray().Reverse().Select(stay => stay.Text("callId"))));
        Assert.That(saved.Texts("calls", "status"), Has.All.EqualTo("Planned"));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(4));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(4));
        Assert.That((await Api.GetAsync("/api/day-plan")).Number("cost"), Is.Zero);
    }

    [Test]
    public async Task Two_planned_calls_can_swap_places()
    {
        var first = await Api.PlannedCallAsync("Alba", "A", "2027-03-01T08:00:00Z");
        var second = await Api.PlannedCallAsync("Brita", "B", "2027-03-01T09:00:00Z");

        var saved = await ReadAsync(await Api.SaveDayPlanAsync(
            Stay(first.Id(), "B", "2027-03-01T09:00:00Z", 2),
            Stay(second.Id(), "A", "2027-03-01T08:00:00Z", 2)));

        Assert.That(saved.Texts("calls", "plannedBerth"), InOrder("B", "A"));
    }

    [Test]
    public async Task A_plan_with_one_bad_stay_saves_none_and_names_each_rule_once()
    {
        var good = await Api.CreateCallAsync(Ship("Alba"));
        var bad = await Api.CreateCallAsync(Ship("Brita", changes: ("length", 100)));

        var problem = await ReadProblemAsync(
            await Api.SaveDayPlanAsync(Stay(good.Id(), "B", MorningArrival, 1), Stay(bad.Id(), "B", MorningArrival, 1)),
            HttpStatusCode.UnprocessableEntity);

        Assert.That(problem.Texts("violations"), InAnyOrder("berth.length", "berth.occupied", "channel.busy"));
        Assert.That((await Api.BoardAsync()).Texts("calls", "status"), Has.All.EqualTo("Waiting"));
    }

    [Test]
    public async Task The_checks_come_in_a_fixed_order()
    {
        var call = (await Api.CreateCallAsync(Ship("Alba", changes: ("length", 500)))).Id();
        var unknown = Guid.NewGuid().ToString();

        async Task ExpectAsync(HttpStatusCode status, params object?[] stays) =>
            await ReadProblemAsync(await Api.SaveDayPlanAsync(stays), status);

        await ExpectAsync(HttpStatusCode.BadRequest);
        await ExpectAsync(HttpStatusCode.BadRequest, [null]);
        await ExpectAsync(HttpStatusCode.BadRequest, Stay(call, "A", MorningArrival, 1), Stay(call, "B", MorningArrival, 1));
        await ExpectAsync(HttpStatusCode.BadRequest, Stay(unknown, "A", MorningArrival, 1), Stay(call, "Z", MorningArrival, 1));
        await ExpectAsync(HttpStatusCode.NotFound, Stay(call, "A", MorningArrival, 9), Stay(unknown, "A", MorningArrival, 1));
        await ExpectAsync(HttpStatusCode.Conflict, Stay(call, "A", MorningArrival, 9));
        await ExpectAsync(HttpStatusCode.UnprocessableEntity, Stay(call, "A", MorningArrival, 1));
        await ReadAsync(await Api.CancelAsync(call, 1));
        await ExpectAsync(HttpStatusCode.Conflict, Stay(call, "A", MorningArrival, 2));
    }

    [Test]
    public async Task Calls_and_closures_at_the_edges_of_time_stop_nobody_else()
    {
        await Api.CreateCallAsync(Ship("First", "0001-01-01T00:00:00Z"));
        await Api.CreateCallAsync(Ship("Last", "9999-12-31T23:59:59.9999999Z", 20160));
        var huge = await Api.SendAsync(HttpMethod.Post, "/api/calls", JsonSerializer.Serialize(Ship("Huge", changes: [("length", decimal.MaxValue), ("draught", decimal.MaxValue)])));
        await ReadAsync(huge, HttpStatusCode.Created);
        await ReadAsync(await Api.CloseAsync("0001-01-01T00:00:00Z", "0001-01-02T00:00:00Z"), HttpStatusCode.Created);
        await ReadAsync(await Api.CloseAsync("9999-12-31T00:00:00Z", "9999-12-31T23:59:59.9999999Z"), HttpStatusCode.Created);
        var normal = await Api.CreateCallAsync(Ship("Alba"));

        var board = await Api.BoardAsync();
        var proposal = await Api.GetAsync("/api/day-plan");

        Assert.That(proposal.Texts("stays", "callId"), InOrder(normal.Id()));
        foreach (var call in board.GetProperty("calls").EnumerateArray())
        {
            await Api.GetAsync($"/api/calls/{call.Id()}/suggestion");
        }
    }

    private static object Stay(string callId, string berth, string arrival, int expectedRevision) =>
        new { callId, berth, arrival, expectedRevision };
}

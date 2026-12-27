using System.Net;
using System.Text;
using SlackWater.Application.Calls;
using SlackWater.Application.DayPlans;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiTest
{
    private const string Morning = "2027-03-01T08:00Z";

    [Test]
    public async Task Proposal_plans_around_the_harbour_and_saves_nothing()
    {
        await Api.PlanAsync(await Api.CreateCallAsync(Morning, 6), "B", Morning);
        var waiting = await Api.CreateCallAsync(Morning, priority: 2);
        var tooDeep = await Api.CreateCallAsync(Morning, draught: 30, priority: 3);

        var proposal = await Api.DayPlanAsync();

        Assert.That(proposal.Stays, Is.EqualTo(new[] { new DayPlanStay(waiting.Id, "A", Utc("2027-03-01 09:00"), 1) }));
        Assert.That(proposal.LeftOut, Is.EqualTo(new[] { tooDeep.Id }));
        Assert.That(proposal.Cost, Is.EqualTo((2 * 60) + (3 * 4320)));
        Assert.That((await Api.BoardAsync()).Calls, Does.Contain(waiting));
    }

    [Test]
    public async Task Accepted_proposal_is_saved_in_the_order_sent()
    {
        for (var i = 0; i < 4; i++)
        {
            await Api.CreateCallAsync(Morning, 2 + i, priority: 1 + i);
        }

        DayPlanStay[] stays = [.. (await Api.DayPlanAsync()).Stays.Reverse()];
        var saved = await HarbourApi.ReadAsync<SaveDayPlanResponse>(await Api.TrySaveDayPlanAsync(stays));

        Assert.That(stays, Has.Length.EqualTo(4));
        Assert.That(
            saved.Calls.Select(call => new DayPlanStay(call.Id, call.PlannedBerth ?? "", call.PlannedArrival.GetValueOrDefault(), call.Revision - 1)),
            Is.EqualTo(stays));
        Assert.That(saved.Calls.Select(call => call.Status), Is.All.EqualTo(CallStatus.Planned));
        Assert.That(await Api.Database.CountAsync("call_events"), Is.EqualTo(8));
        Assert.That(await Api.Database.CountAsync("outbox_messages"), Is.EqualTo(8));
    }

    [Test]
    public async Task Two_planned_ships_may_swap_places()
    {
        var first = await Api.PlanAsync(await Api.CreateCallAsync(Morning), "A", Morning);
        var second = await Api.PlanAsync(await Api.CreateCallAsync(Morning), "C", "2027-03-01T09:00Z");

        var saved = await HarbourApi.ReadAsync<SaveDayPlanResponse>(await Api.TrySaveDayPlanAsync(
            new DayPlanStay(first.Id, "C", Utc("2027-03-01 09:00"), 2), new DayPlanStay(second.Id, "A", Utc("2027-03-01 08:00"), 2)));

        Assert.That((saved.Calls[0].PlannedBerth, saved.Calls[1].PlannedBerth), Is.EqualTo(("C", "A")));
    }

    [Test]
    public async Task One_bad_stay_keeps_the_whole_plan_from_being_saved()
    {
        var good = await Api.CreateCallAsync(Morning);
        var bad = await Api.CreateCallAsync(Morning, length: 100);
        var worse = await Api.CreateCallAsync(Morning, length: 100);

        var codes = await HarbourApi.ReadViolationsAsync(await Api.TrySaveDayPlanAsync(
            new DayPlanStay(good.Id, "A", Utc("2027-03-01 17:00"), 1),
            new DayPlanStay(bad.Id, "B", Utc("2027-03-01 08:00"), 1),
            new DayPlanStay(worse.Id, "B", Utc("2027-03-01 08:00"), 1)));

        Assert.That(codes, Is.EquivalentTo(new[] { ViolationCodes.BerthLength, ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy }));
        Assert.That((await Api.BoardAsync()).Calls.Select(call => call.Status), Is.All.EqualTo(CallStatus.Waiting));
        Assert.That(await Api.Database.CountAsync("call_events"), Is.EqualTo(3));
    }

    [Test]
    public async Task Checks_go_from_input_to_calls_to_revisions()
    {
        CallResponse call = await Api.CreateCallAsync(Morning);
        var stale = new DayPlanStay(call.Id, "A", Utc("2027-04-01"), 7);
        var unknown = stale with { CallId = Guid.NewGuid() };

        await HarbourApi.ReadProblemAsync(await Api.TrySaveDayPlanAsync(), 400);
        await HarbourApi.ReadProblemAsync(await Api.TrySaveDayPlanAsync(stale, stale), 400);
        await HarbourApi.ReadProblemAsync(await Api.TrySaveDayPlanAsync(unknown, stale with { Berth = "Z" }), 400);
        await HarbourApi.ReadProblemAsync(await Api.TrySaveDayPlanAsync(stale, unknown), 404);
        await HarbourApi.ReadProblemAsync(await Api.TrySaveDayPlanAsync(stale), 409);
    }

    [TestCase("""{"stays":null}""")]
    [TestCase("""{"stays":[null]}""")]
    [TestCase("""{"stays":[{"berth":"A"}]}""")]
    public async Task Incomplete_plans_are_refused(string json)
    {
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        await HarbourApi.ReadProblemAsync(await Api.Client.PutAsync(new Uri("/api/day-plan", UriKind.Relative), content), 400);
    }

    [Test]
    public async Task Plans_that_compete_never_both_succeed()
    {
        var first = await Api.CreateCallAsync(Morning);
        var second = await Api.CreateCallAsync(Morning);

        var responses = await Task.WhenAll(
            Api.TrySaveDayPlanAsync(new DayPlanStay(first.Id, "A", Utc("2027-03-01 08:00"), 1)),
            Api.TrySaveDayPlanAsync(new DayPlanStay(second.Id, "A", Utc("2027-03-01 08:00"), 1)),
            Api.TryPlanAsync(first.Id, "C", "2027-03-01T08:30Z", 1));

        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
    }
}

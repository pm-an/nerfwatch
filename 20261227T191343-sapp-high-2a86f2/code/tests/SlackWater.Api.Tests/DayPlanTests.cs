using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiTest
{
    [Test]
    public async Task Proposes_a_plan_around_the_stays_already_planned_and_saves_nothing()
    {
        await PlanAsync(await CreateAsync(Barge()), "A", Morning);
        var minor = await CreateAsync(Barge("2027-03-01T09:00:00Z", 60, priority: 1));
        var major = await CreateAsync(Barge("2027-03-01T09:00:00Z", 60, priority: 5));
        var giant = await CreateAsync(Barge(draught: 60, priority: 2));

        var proposal = await GetAsync("/api/day-plan");

        // The channel is busy until 08:00 and from 10:00, so the two ships enter after each other around it.
        var stays = proposal["stays"]!.AsArray();
        Assert.That(stays.Select(stay => Text(stay!, "callId")), Is.EqualTo(new[] { Text(major, "id"), Text(minor, "id") }));
        Assert.That(stays[0]!["expectedRevision"]!.GetValue<int>(), Is.EqualTo(1));
        Assert.That(Texts(proposal["leftOut"]), Is.EqualTo(new[] { Text(giant, "id") }));
        Assert.That(proposal["cost"]!.GetValue<int>(), Is.EqualTo(CostOf(stays, "2027-03-01T09:00:00Z") + (2 * 4320)));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(5));
    }

    [Test]
    public async Task An_accepted_proposal_saves_every_stay_in_the_order_sent()
    {
        await CreateAsync(Barge());
        await CreateAsync(Barge());
        var stays = (await GetAsync("/api/day-plan"))["stays"]!.DeepClone();

        var saved = await ReadAsync(await SaveAsync(new JsonObject { ["stays"] = stays.DeepClone() }));

        var calls = saved["calls"]!.AsArray();
        Assert.That(calls.Select(call => Text(call!, "id")), Is.EqualTo(stays.AsArray().Select(stay => Text(stay!, "callId"))));
        Assert.That(calls.Select(call => Text(call!, "status")), Is.All.EqualTo("Planned"));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(4));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(4));
    }

    [Test]
    public async Task Two_planned_calls_may_swap_places()
    {
        var first = await PlanAsync(await CreateAsync(Barge()), "A", Morning);
        var second = await PlanAsync(await CreateAsync(Barge()), "C", "2027-03-01T09:00:00Z");
        var saved = await ReadAsync(await SaveAsync(DayPlan(Stay(first, "C", "2027-03-01T09:00:00Z"), Stay(second, "A", Morning))));
        AssertList(saved["calls"]!.AsArray().Select(call => Text(call!, "plannedBerth")), "C", "A");
    }

    [Test]
    public async Task Saves_nothing_when_one_stay_breaks_a_rule_and_names_each_rule_once()
    {
        var (first, second) = (await CreateAsync(Barge()), await CreateAsync(Barge()));
        var answer = await SaveAsync(DayPlan(Stay(first, "A", Morning), Stay(second, "A", Morning)));
        var problem = await ReadProblemAsync(answer, HttpStatusCode.UnprocessableEntity);
        AssertList(Texts(problem["violations"]), "channel.busy", "berth.occupied");
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(2));
    }

    [Test]
    public async Task Checks_input_then_calls_then_revisions_then_rules()
    {
        var call = await CreateAsync(Barge());
        var unknown = new JsonObject { ["id"] = Guid.NewGuid().ToString(), ["revision"] = 1 };
        var stale = new JsonObject { ["id"] = Text(call, "id"), ["revision"] = 7 };

        await ReadProblemAsync(await SaveAsync(DayPlan(Stay(unknown, "X", Morning))), HttpStatusCode.BadRequest);
        await ReadProblemAsync(await SaveAsync(DayPlan(Stay(stale, "A", Morning), Stay(unknown, "A", Morning))), HttpStatusCode.NotFound);
        await ReadProblemAsync(await SaveAsync(DayPlan(Stay(stale, "A", "2030-01-01T00:00:00Z"))), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Refuses_a_plan_without_stays_or_with_a_call_twice()
    {
        var call = await CreateAsync(Barge());
        await ReadProblemAsync(await SaveAsync(DayPlan()), HttpStatusCode.BadRequest);
        await ReadProblemAsync(await SaveAsync([]), HttpStatusCode.BadRequest);
        await ReadProblemAsync(await SaveAsync(new JsonObject { ["stays"] = new JsonArray(null, null) }), HttpStatusCode.BadRequest);
        await ReadProblemAsync(
            await SaveAsync(DayPlan(Stay(call, "A", Morning), Stay(call, "C", "2027-03-01T12:00:00Z"))),
            HttpStatusCode.BadRequest);
    }

    private static int CostOf(JsonArray stays, string requested)
    {
        var waits = stays.Select(stay => (int)(stay!["arrival"]!.GetValue<DateTimeOffset>() - DateTimeOffset.Parse(requested, null)).TotalMinutes).ToArray();
        return (5 * waits[0]) + waits[1];
    }

    private Task<HttpResponseMessage> SaveAsync(JsonObject plan) => Client.PutAsJsonAsync("/api/day-plan", plan);
}

using System.Net;
using System.Text.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiTest
{
    [Test]
    public async Task A_proposal_saves_nothing_and_can_be_accepted_as_a_whole()
    {
        var first = await CreateCallAsync(priority: 2, vessel: "First");
        var second = await CreateCallAsync(priority: 5, vessel: "Second");
        var huge = await CreateCallAsync(length: 900, vessel: "Huge");

        var proposal = await GetAsync("/api/day-plan");

        var stays = proposal.GetProperty("stays");
        Assert.That(Texts(stays, "callId"), Is.EquivalentTo(Words(Id(first), Id(second))));
        Assert.That(proposal.GetProperty("leftOut").GetArrayLength(), Is.EqualTo(1));
        Assert.That(proposal.GetProperty("leftOut")[0].GetString(), Is.EqualTo(Id(huge)));
        Assert.That(proposal.GetProperty("cost").GetInt32(), Is.GreaterThanOrEqualTo(4320));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(3));

        var saved = await PutAsync("/api/day-plan", new { stays });

        Assert.That(Texts(saved.GetProperty("calls"), "id"), Is.EqualTo(Texts(stays, "callId")));
        Assert.That(Texts(saved.GetProperty("calls"), "status"), Is.All.EqualTo("Planned"));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(5));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(5));
    }

    [Test]
    public async Task Two_planned_calls_may_swap_places_in_one_request()
    {
        var first = await CreateCallAsync(draught: 4);
        var second = await CreateCallAsync(draught: 4);
        await PlanAsync(first, "A", "2027-03-01T06:00:00Z");
        await PlanAsync(second, "C", "2027-03-01T08:00:00Z");

        var saved = await PutAsync("/api/day-plan", new
        {
            stays = new[] { Stay(first, "C", "08:00", 2), Stay(second, "A", "06:00", 2) },
        });

        Assert.That(Texts(saved.GetProperty("calls"), "plannedBerth"), Is.EqualTo(Words("C", "A")));
    }

    [Test]
    public async Task One_bad_stay_saves_none_and_each_broken_rule_is_named_once()
    {
        var first = await CreateCallAsync();
        var second = await CreateCallAsync();
        var third = await CreateCallAsync(draught: 3);

        var problem = await PutAsync(
            "/api/day-plan",
            new { stays = new[] { Stay(first, "A", "08:00"), Stay(second, "A", "08:00"), Stay(third, "C", "10:00") } },
            HttpStatusCode.UnprocessableEntity);

        var violations = problem.GetProperty("violations").EnumerateArray().Select(code => code.GetString());
        Assert.That(violations, Is.EquivalentTo(Words("berth.occupied", "channel.busy")));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(3));
    }

    [Test]
    public async Task A_day_plan_is_checked_for_input_ids_and_revisions_in_that_order()
    {
        var call = await CreateCallAsync();
        var unknown = new { callId = Guid.NewGuid(), berth = "A", arrival = "2027-03-01T08:00:00Z", expectedRevision = 1 };

        await PutAsync("/api/day-plan", new { stays = Array.Empty<object>() }, HttpStatusCode.BadRequest);
        await PutAsync("/api/day-plan", new { stays = new object?[] { null } }, HttpStatusCode.BadRequest);
        await PutAsync("/api/day-plan", new { stays = new[] { unknown, unknown } }, HttpStatusCode.BadRequest);
        await PutAsync("/api/day-plan", new { stays = new[] { Stay(call, "Z", "08:00", 9) } }, HttpStatusCode.BadRequest);
        await PutAsync("/api/day-plan", new { stays = new object[] { Stay(call, "A", "08:00", 9), unknown } }, HttpStatusCode.NotFound);
        await PutAsync("/api/day-plan", new { stays = new[] { Stay(call, "B", "12:00", 9) } }, HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Without_waiting_calls_the_proposal_is_empty()
    {
        var proposal = await GetAsync("/api/day-plan");

        Assert.That(proposal.GetProperty("stays").GetArrayLength(), Is.Zero);
        Assert.That(proposal.GetProperty("cost").GetInt32(), Is.Zero);
    }

    private static object Stay(JsonElement call, string berth, string time, int revision = 1) =>
        new { callId = Id(call), berth, arrival = $"2027-03-01T{time}:00Z", expectedRevision = revision };
}

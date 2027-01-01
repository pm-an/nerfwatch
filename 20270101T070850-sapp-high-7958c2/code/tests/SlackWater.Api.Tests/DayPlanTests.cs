using System.Net;
using System.Text.Json;

namespace SlackWater.Api.Tests;

public class DayPlanTests : ApiTest
{
    [Test]
    public async Task Proposal_covers_all_open_calls_and_saves_nothing()
    {
        var urgent = await CreateAsync(NewCall("Urgent", priority: 5));
        var patient = await CreateAsync(NewCall("Patient"));
        var impossible = await CreateAsync(NewCall("Impossible", draught: 30, priority: 2));

        var proposal = await GetAsync("/api/day-plan");

        var stays = proposal.GetProperty("stays").EnumerateArray().ToDictionary(stay => stay.GetProperty("callId").GetGuid());
        Assert.Multiple(() =>
        {
            Assert.That(stays.Keys, Is.EquivalentTo(new[] { urgent, patient }));
            Assert.That(stays[urgent].GetProperty("arrival").GetString(), Is.EqualTo("2027-03-01T08:00:00Z"));
            Assert.That(stays[patient].GetProperty("arrival").GetString(), Is.EqualTo("2027-03-01T09:00:00Z"));
            Assert.That(stays[urgent].GetProperty("expectedRevision").GetInt32(), Is.EqualTo(1));
            Assert.That(proposal.GetProperty("leftOut").EnumerateArray().Single().GetGuid(), Is.EqualTo(impossible));
            Assert.That(proposal.GetProperty("cost").GetInt32(), Is.EqualTo(60 + (2 * 4320)));
        });
        Assert.That(await CountAsync("call_events"), Is.EqualTo(3));
    }

    [Test]
    public async Task Proposal_without_open_calls_is_empty()
    {
        var proposal = await GetAsync("/api/day-plan");

        Assert.That(proposal.GetRawText(), Is.EqualTo("""{"stays":[],"leftOut":[],"cost":0}"""));
    }

    [Test]
    public async Task Accepted_proposal_is_saved_as_a_whole_in_the_order_sent()
    {
        for (var i = 0; i < 3; i++)
        {
            await CreateAsync(NewCall($"Ship {i}"));
        }

        var stays = (await GetAsync("/api/day-plan")).GetProperty("stays");
        var saved = (await SaveAsync(stays, HttpStatusCode.OK)).GetProperty("calls");

        Assert.That(Ids(saved, "id"), Is.EqualTo(Ids(stays, "callId")));
        Assert.That(saved.EnumerateArray().Select(call => call.GetProperty("status").GetString()), Is.All.EqualTo("Planned"));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(6));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(6));
    }

    [Test]
    public async Task Two_planned_calls_may_swap_places_in_one_request()
    {
        var first = await CreateAsync(NewCall());
        var second = await CreateAsync(NewCall());
        await PlanAsync(first, "A", "2027-03-01T06:00:00Z");
        await PlanAsync(second, "C", "2027-03-01T08:00:00Z");

        await PlanAsync(first, "C", "2027-03-01T08:00:00Z", revision: 2, HttpStatusCode.UnprocessableEntity);
        await SaveAsync(new[] { Stay(first, "C", "2027-03-01T08:00:00Z", 2), Stay(second, "A", "2027-03-01T06:00:00Z", 2) }, HttpStatusCode.OK);

        Assert.That((await FindOnBoardAsync(second)).GetProperty("plannedBerth").GetString(), Is.EqualTo("A"));
    }

    [Test]
    public async Task One_bad_stay_stops_all_and_every_code_is_listed_once()
    {
        var good = await CreateAsync(NewCall());
        var clash = await CreateAsync(NewCall());
        var powerless = await CreateAsync(NewCall(needsShorePower: true));

        var problem = await SaveAsync(
            new[] { Stay(good, "A", "2027-03-01T08:00:00Z"), Stay(clash, "C", "2027-03-01T08:30:00Z"), Stay(powerless, "B", "2027-03-01T16:00:00Z") },
            HttpStatusCode.UnprocessableEntity);

        AssertViolations(problem, "channel.busy", "berth.power");
        Assert.That(await CountAsync("call_events"), Is.EqualTo(3));
    }

    [Test]
    public async Task Day_plan_is_checked_for_400_then_404_then_409()
    {
        var id = await CreateAsync(NewCall());
        var valid = Stay(id, "A", "2027-03-01T08:00:00Z");

        await SaveAsync(Array.Empty<object>(), HttpStatusCode.BadRequest);
        await SaveAsync(new object?[] { null }, HttpStatusCode.BadRequest);
        await SaveAsync(new[] { valid, valid }, HttpStatusCode.BadRequest);
        await SaveAsync(new[] { valid, Stay(Guid.NewGuid(), "X", "2027-03-01T08:00:00Z") }, HttpStatusCode.BadRequest);
        await SaveAsync(new[] { Stay(id, "A", "2027-03-01T08:00:00Z", 9), Stay(Guid.NewGuid(), "A", "2027-03-01T12:00:00Z") }, HttpStatusCode.NotFound);
        await SaveAsync(new[] { Stay(id, "A", "2040-03-01T08:00:00Z", 9) }, HttpStatusCode.Conflict);
        Assert.That(await CountAsync("call_events"), Is.EqualTo(1));
    }

    private static object Stay(Guid callId, string berth, string arrival, int expectedRevision = 1) => new { callId, berth, arrival, expectedRevision };

    private static IEnumerable<Guid> Ids(JsonElement items, string name) => items.EnumerateArray().Select(item => item.GetProperty(name).GetGuid());

    private Task<JsonElement> SaveAsync(object stays, HttpStatusCode expected) =>
        SendAsync(HttpMethod.Put, "/api/day-plan", new { stays }, expected);
}

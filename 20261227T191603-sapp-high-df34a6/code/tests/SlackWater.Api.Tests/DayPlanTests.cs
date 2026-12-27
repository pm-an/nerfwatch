using System.Net;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiTest
{
    private const string Address = "/api/day-plan";

    [Test]
    public async Task Without_open_calls_the_proposal_is_empty()
    {
        await PlanAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");

        Assert.That((await GetAsync(Address)).ToJsonString(), Is.EqualTo("""{"stays":[],"leftOut":[],"cost":0}"""));
    }

    [Test]
    public async Task A_proposal_covers_every_open_call_changes_nothing_and_can_be_saved()
    {
        var planned = await PlanAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");
        await CreateCallAsync(("vesselName", "Borealis"), ("priority", 3));
        await CreateCallAsync(("vesselName", "Corona"));
        var tooDeep = await CreateCallAsync(("vesselName", "Deep"), ("draught", 30), ("priority", 2));

        var proposal = await GetAsync(Address);

        // The channel is free again at 17:45 and at 18:45; the other ship leaves from 19:45 to 20:45.
        var stays = proposal.Items("stays");
        Assert.Multiple(() =>
        {
            Assert.That(stays, Has.Count.EqualTo(2));
            Assert.That(stays.Select(stay => stay.Number("expectedRevision")), Is.All.EqualTo(1));
            Assert.That(stays.Select(stay => stay.Text("callId")), Has.None.EqualTo(planned.Text("id")));
            Assert.That(proposal.Texts("leftOut"), Is.EqualTo([tooDeep.Text("id")]));
        });
        var waits = stays.Select(stay => (int)(stay["arrival"]!.GetValue<DateTimeOffset>() - DateTimeOffset.Parse("2027-03-01T10:00:00Z")).TotalMinutes).ToArray();
        Assert.That(proposal.Number("cost"), Is.EqualTo((3 * waits[0]) + waits[1] + (2 * 4320)));
        Assert.That(await Server.CountAsync("call_events"), Is.EqualTo(5));

        var saved = await (await PutAsync(Address, new JsonObject { ["stays"] = proposal["stays"]!.DeepClone() })).ReadAsync(HttpStatusCode.OK);

        Assert.That(saved.Items("calls").Select(call => call.Text("id")), Is.EqualTo(stays.Select(stay => stay.Text("callId"))));
        Assert.That(saved.Items("calls").Select(call => call.Text("status")), Is.All.EqualTo("Planned"));
        Assert.That(await Server.CountAsync("call_events"), Is.EqualTo(7));
        Assert.That(await Server.CountAsync("outbox_messages"), Is.EqualTo(7));
    }

    [Test]
    public async Task Two_planned_calls_can_swap_places()
    {
        var first = await PlanAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");
        var second = await PlanAsync(await CreateCallAsync(), "A", "2027-03-01T17:45:00Z");
        await (await TryPlanAsync(first, "A", "2027-03-01T17:45:00Z")).ReadProblemAsync(HttpStatusCode.UnprocessableEntity);

        var saved = await (await SaveAsync(StayOf(second, "B", "2027-03-01T16:45:00Z"), StayOf(first, "A", "2027-03-01T17:45:00Z")))
            .ReadAsync(HttpStatusCode.OK);

        Assert.That(saved.Items("calls").Select(call => call.Text("plannedBerth")), Is.EqualTo(["B", "A"]));
        Assert.That(await HistoryOfAsync(first), Is.EqualTo(["Replanned", "Planned", "Created"]));
    }

    [Test]
    public async Task One_bad_stay_saves_none_and_the_answer_names_each_broken_rule_once()
    {
        var good = await CreateCallAsync();
        var shallow = await CreateCallAsync(("needsShorePower", true));
        var unlit = await CreateCallAsync(("needsShorePower", true));

        var problem = await (await SaveAsync(
                StayOf(good, "A", "2027-03-01T16:45:00Z"),
                StayOf(shallow, "B", "2027-03-01T11:00:00Z"),
                StayOf(unlit, "B", "2027-03-02T05:00:00Z")))
            .ReadProblemAsync(HttpStatusCode.UnprocessableEntity);

        Assert.That(problem.Texts("violations"), Is.EquivalentTo(["berth.power", "channel.depth", "berth.depth"]));
        Assert.That(await HistoryOfAsync(good), Is.EqualTo(["Created"]));
    }

    [Test]
    public async Task Sent_stays_are_checked_against_each_other()
    {
        var problem = await (await SaveAsync(
                StayOf(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z"),
                StayOf(await CreateCallAsync(), "B", "2027-03-01T17:00:00Z")))
            .ReadProblemAsync(HttpStatusCode.UnprocessableEntity);

        Assert.That(problem.Texts("violations"), Is.EquivalentTo(["berth.occupied", "channel.busy"]));
    }

    [Test]
    public async Task Checks_run_in_the_order_input_id_revision_rules()
    {
        const string low = "2027-03-01T12:00:00Z";
        var call = await CreateCallAsync();
        var stale = await CreateCallAsync();
        stale["revision"] = 9;
        var unknown = new JsonObject { ["id"] = Guid.NewGuid().ToString(), ["revision"] = 1 };

        await (await SaveAsync(StayOf(unknown, "B", low), StayOf(call, "Z", low))).ReadProblemAsync(HttpStatusCode.BadRequest);
        await (await SaveAsync(StayOf(stale, "B", low), StayOf(unknown, "B", low))).ReadProblemAsync(HttpStatusCode.NotFound);
        await (await SaveAsync(StayOf(call, "B", low), StayOf(stale, "B", low))).ReadProblemAsync(HttpStatusCode.Conflict);
        await (await SaveAsync(StayOf(call, "B", low))).ReadProblemAsync(HttpStatusCode.UnprocessableEntity);
    }

    [Test]
    public async Task No_stays_the_same_call_twice_and_an_empty_place_are_refused()
    {
        var stay = StayOf(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");

        await (await SaveAsync()).ReadProblemAsync(HttpStatusCode.BadRequest);
        await (await SaveAsync(stay, stay.DeepClone())).ReadProblemAsync(HttpStatusCode.BadRequest);
        await (await SaveAsync(stay.DeepClone(), null)).ReadProblemAsync(HttpStatusCode.BadRequest);
    }

    private Task<HttpResponseMessage> SaveAsync(params JsonNode?[] stays) =>
        PutAsync(Address, new JsonObject { ["stays"] = new JsonArray(stays) });
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

internal sealed class DayPlanTests : ApiTest
{
    private const string Path = "/api/day-plan";

    [Test]
    public async Task Without_waiting_calls_the_proposal_is_empty()
    {
        await PlannedAsync("A", Morning, NewCall());

        var proposal = await ReadAsync(await Client.GetAsync(Path));

        Assert.That(proposal.ToJsonString(), Is.EqualTo("""{"stays":[],"leftOut":[],"cost":0}"""));
    }

    [Test]
    public async Task A_proposal_saves_nothing_and_can_be_accepted_as_a_whole()
    {
        var important = NewCall("Important");
        important["priority"] = 5;
        await CreateAsync(NewCall("Other"));
        await CreateAsync(important);
        var never = await CreateAsync(NewCall("Never", draught: 20));

        var proposal = await ReadAsync(await Client.GetAsync(Path));

        // The channel is free again for the second ship one hour after the first one uses it.
        Assert.That((int)proposal["cost"]!, Is.EqualTo(60 + 4320));
        Assert.That(proposal["leftOut"]!.AsArray().Select(id => (string)id!), Is.EqualTo(new[] { (string)never["id"]! }));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(3));

        var saved = await ReadAsync(await Client.PutAsJsonAsync(Path, new JsonObject { ["stays"] = proposal["stays"]!.DeepClone() }));

        Assert.That(
            saved["calls"]!.AsArray().Select(call => ((string)call!["id"]!, (string)call["plannedArrival"]!)),
            Is.EqualTo(proposal["stays"]!.AsArray().Select(stay => ((string)stay!["callId"]!, (string)stay["arrival"]!))));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(5));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(5));
    }

    [Test]
    public async Task Two_planned_calls_swap_places_in_one_request()
    {
        var first = await PlannedAsync("A", Morning, NewCall());
        var second = await PlannedAsync("C", Evening, NewCall());

        var saved = await ReadAsync(await Client.PutAsJsonAsync(Path, DayPlan(Stay(second, "A", Morning), Stay(first, "C", Evening))));

        Assert.That(
            saved["calls"]!.AsArray().Select(call => (string)call!["id"]!),
            Is.EqualTo(new[] { (string)second["id"]!, (string)first["id"]! }));
    }

    [Test]
    public async Task One_broken_stay_keeps_all_of_them_from_being_saved()
    {
        var fine = await CreateAsync(NewCall());
        var late = await CreateAsync(NewCall());
        var later = await CreateAsync(NewCall());

        var problem = await ReadAsync(
            await Client.PutAsJsonAsync(
                Path,
                DayPlan(Stay(fine, "A", Morning), Stay(late, "B", "2030-01-01T00:00:00Z"), Stay(later, "B", "2031-01-01T00:00:00Z"))),
            HttpStatusCode.UnprocessableEntity);

        Assert.That(Violations(problem).Single(), Is.EqualTo("tide.unknown"));
        Assert.That((string)(await OnBoardAsync(fine))["status"]!, Is.EqualTo("Waiting"));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(3));
    }

    [Test]
    public async Task Stays_in_one_request_can_be_in_each_others_way()
    {
        var one = await CreateAsync(NewCall());
        var two = await CreateAsync(NewCall());

        var problem = await ReadAsync(
            await Client.PutAsJsonAsync(Path, DayPlan(Stay(one, "A", Morning), Stay(two, "C", Morning))),
            HttpStatusCode.UnprocessableEntity);

        Assert.That(Violations(problem).Single(), Is.EqualTo("channel.busy"));
    }

    [Test]
    public async Task Checks_run_from_input_to_id_to_revision()
    {
        var call = await CreateAsync(NewCall());
        var unknown = Stay(call, "A", Morning);
        unknown["callId"] = Guid.NewGuid().ToString();
        var stale = Stay(call, "A", Morning);
        stale["expectedRevision"] = 9;

        await ReadAsync(await Client.PutAsJsonAsync(Path, DayPlan()), HttpStatusCode.BadRequest);
        await ReadAsync(await Client.PutAsJsonAsync(Path, new JsonObject { ["stays"] = new JsonArray([null]) }), HttpStatusCode.BadRequest);
        await ReadAsync(await Client.PutAsJsonAsync(Path, DayPlan(Stay(call, "A", Morning), Stay(call, "C", Evening))), HttpStatusCode.BadRequest);
        await ReadAsync(await Client.PutAsJsonAsync(Path, DayPlan((JsonObject)unknown.DeepClone(), Stay(call, "Z", Morning))), HttpStatusCode.BadRequest);
        await ReadAsync(await Client.PutAsJsonAsync(Path, DayPlan((JsonObject)stale.DeepClone(), unknown)), HttpStatusCode.NotFound);
        await ReadAsync(await Client.PutAsJsonAsync(Path, DayPlan(stale)), HttpStatusCode.Conflict);
    }
}

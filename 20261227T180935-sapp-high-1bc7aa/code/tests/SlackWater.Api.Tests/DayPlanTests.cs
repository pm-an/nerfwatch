using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiTest
{
    [Test]
    public async Task Proposal_saves_nothing_and_can_be_accepted_as_it_is()
    {
        var urgent = await Api.CreateCallAsync(priority: 5);
        var patient = await Api.CreateCallAsync(priority: 1);
        var hopeless = await Api.CreateCallAsync(length: 500, priority: 2);

        var proposal = await Api.GetAsync("/api/day-plan");

        var stays = proposal["stays"]!.AsArray();
        Assert.That(stays.Select(stay => (string?)stay!["callId"]), Is.EqualTo(new[] { (string?)urgent["id"], (string?)patient["id"] }));
        Assert.That(stays.Select(stay => (string?)stay!["arrival"]), Is.EqualTo(Texts("2027-03-01T08:00:00Z", "2027-03-01T09:00:00Z")));
        Assert.That(proposal["leftOut"]!.AsArray().Select(id => (string?)id), Is.EqualTo(new[] { (string?)hopeless["id"] }));
        Assert.That((int)proposal["cost"]!, Is.EqualTo(60 + (2 * 4320)));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(3));

        var saved = await SlackWaterApi.ReadAsync(await SaveAsync(new JsonObject { ["stays"] = stays.DeepClone() }));

        Assert.That(saved["calls"]!.AsArray().Select(call => (string?)call!["status"]), Is.All.EqualTo("Planned"));
        Assert.That(saved["calls"]!.AsArray().Select(call => (string?)call!["id"]), Is.EqualTo(stays.Select(stay => (string?)stay!["callId"])));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(5));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(5));
    }

    [Test]
    public async Task Two_planned_calls_can_swap_places()
    {
        var first = await Api.CreatePlannedCallAsync("A", "2027-03-01T06:00:00Z");
        var second = await Api.CreatePlannedCallAsync("A", "2027-03-01T10:00:00Z");

        var saved = await SlackWaterApi.ReadAsync(await SaveAsync(Plan(Stay(second, "A", "2027-03-01T06:00:00Z"), Stay(first, "A", "2027-03-01T10:00:00Z"))));

        Assert.That(saved["calls"]!.AsArray().Select(call => (string?)call!["id"]), Is.EqualTo(new[] { (string?)second["id"], (string?)first["id"] }));
    }

    [Test]
    public async Task Plan_with_one_bad_stay_saves_none_and_lists_each_rule_once()
    {
        var calls = new[] { await Api.CreateCallAsync(), await Api.CreateCallAsync(), await Api.CreateCallAsync(length: 100) };

        var answer = await SaveAsync(Plan(
            Stay(calls[0], "A", "2027-03-01T08:00:00Z"), Stay(calls[1], "A", "2027-03-01T08:00:00Z"), Stay(calls[2], "B", "2027-03-02T08:00:00Z")));

        var problem = await SlackWaterApi.ReadProblemAsync(answer, HttpStatusCode.UnprocessableEntity);
        Assert.That(
            problem["violations"]!.AsArray().Select(code => (string?)code),
            Is.EquivalentTo(Texts("berth.occupied", "channel.busy", "berth.length")));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(3));
    }

    [Test]
    public async Task Checks_run_in_the_order_input_id_revision_rules()
    {
        var call = await Api.CreateCallAsync();
        var unknown = Stay(call, "A", "2027-03-01T08:00:00Z");
        unknown["callId"] = Guid.NewGuid().ToString();
        var stale = Stay(call, "A", "2030-03-01T08:00:00Z");
        stale["expectedRevision"] = 4;

        await SlackWaterApi.ReadProblemAsync(await SaveAsync(Plan()), HttpStatusCode.BadRequest);
        await SlackWaterApi.ReadProblemAsync(await SaveAsync(new JsonObject { ["stays"] = new JsonArray(null, null) }), HttpStatusCode.BadRequest);
        await SlackWaterApi.ReadProblemAsync(await SaveAsync(Plan(stale.DeepClone(), stale.DeepClone())), HttpStatusCode.BadRequest);
        await SlackWaterApi.ReadProblemAsync(await SaveAsync(Plan(unknown.DeepClone(), Stay(call, "X", "2027-03-01T08:00:00Z"))), HttpStatusCode.BadRequest);
        await SlackWaterApi.ReadProblemAsync(await SaveAsync(Plan(stale.DeepClone(), unknown)), HttpStatusCode.NotFound);
        await SlackWaterApi.ReadProblemAsync(await SaveAsync(Plan(stale)), HttpStatusCode.Conflict);
    }

    private Task<HttpResponseMessage> SaveAsync(JsonNode plan) => Api.Client.PutAsJsonAsync("/api/day-plan", plan);

    private static JsonObject Plan(params JsonNode?[] stays) => new() { ["stays"] = new JsonArray(stays) };

    private static JsonObject Stay(JsonNode call, string berth, string arrival) => new()
    {
        ["callId"] = (string?)call["id"],
        ["berth"] = berth,
        ["arrival"] = arrival,
        ["expectedRevision"] = (int)call["revision"]!,
    };
}

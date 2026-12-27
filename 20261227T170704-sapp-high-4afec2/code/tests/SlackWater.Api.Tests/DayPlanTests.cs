using static SlackWater.Api.Tests.HarbourApi;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiTest
{
    [Test]
    public async Task Without_open_calls_the_proposal_is_empty() =>
        Assert.That(
            (await Api.GetAsync("api/day-plan")).ToJsonString(), Is.EqualTo("""{"stays":[],"leftOut":[],"cost":0}"""));

    [Test]
    public async Task Proposal_covers_open_calls_around_the_planned_ones_and_saves_nothing()
    {
        await Api.CreatePlannedAsync("B", "2027-03-01T10:00:00Z");
        var replan = await Api.CreatePlannedAsync("A", "2027-03-02T10:00:00Z", new { requestedArrival = "2027-03-02T10:00:00Z" });
        await Api.CloseAsync("2027-03-02T09:00:00Z", "2027-03-02T09:30:00Z");
        var waiting = await Api.CreateCallAsync(new { priority = 2 });
        var tooDeep = await Api.CreateCallAsync(new { draught = 30, priority = 3 });

        var proposal = await Api.GetAsync("api/day-plan");
        Assert.Multiple(async () =>
        {
            Assert.That(Listed(proposal["stays"], "callId"), Is.EqualTo($"{waiting["id"]}, {replan["id"]}"));
            Assert.That(Listed(proposal["stays"], "arrival"), Is.EqualTo("2027-03-01T11:00:00Z, 2027-03-02T10:30:00Z"));
            Assert.That(proposal["leftOut"]!.AsArray().Single()!.GetValue<string>(), Is.EqualTo(tooDeep["id"]!.GetValue<string>()));
            Assert.That(proposal["cost"]!.GetValue<int>(), Is.EqualTo((2 * 60) + 30 + (3 * 4320)));
            Assert.That(await Api.HistoryAsync(waiting), Is.EqualTo("Created"));
        });

        var saved = await SaveAsync(proposal["stays"]!);
        Assert.That(saved.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await Api.HistoryAsync(replan), Is.EqualTo("Replanned, ClosureAffected, Planned, Created"));
    }

    [Test]
    public async Task Two_planned_calls_may_swap_places_and_are_answered_in_the_order_sent()
    {
        var first = await Api.CreatePlannedAsync("B", "2027-03-01T10:00:00Z");
        var second = await Api.CreatePlannedAsync("A", "2027-03-01T11:00:00Z");
        var before = await Api.CountAsync("outbox_messages");
        var answer = await SaveAsync(Stays(Stay(second, "B", "2027-03-01T10:00:00Z"), Stay(first, "A", "2027-03-01T11:00:00Z")));
        var calls = (await ReadAsync(answer))["calls"];
        Assert.Multiple(async () =>
        {
            Assert.That(Listed(calls, "id"), Is.EqualTo($"{second["id"]}, {first["id"]}"));
            Assert.That(Listed(calls, "plannedBerth"), Is.EqualTo("B, A"));
            Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(before + 2));
            Assert.That(await Api.HistoryAsync(first), Is.EqualTo("Replanned, Planned, Created"));
        });
    }

    [Test]
    public async Task One_bad_stay_saves_none_and_every_broken_rule_is_named_once()
    {
        var good = await Api.CreateCallAsync();
        var clash = await Api.CreateCallAsync();
        var lengthy = await Api.CreateCallAsync(new { length = 100 });
        var answer = await SaveAsync(Stays(
            Stay(good, "B", "2027-03-01T10:00:00Z"), Stay(clash, "B", "2027-03-01T10:00:00Z"), Stay(lengthy, "B", "2027-03-02T10:00:00Z")));
        await AssertProblemAsync(answer, HttpStatusCode.UnprocessableEntity);
        Assert.Multiple(async () =>
        {
            Assert.That(await ViolationsAsync(answer), Is.EqualTo("berth.length, berth.occupied, channel.busy"));
            Assert.That(await Api.HistoryAsync(good), Is.EqualTo("Created"));
        });
    }

    [Test]
    public async Task Checks_come_in_the_order_400_404_409_422()
    {
        var call = await Api.CreateCallAsync(new { length = 1000 });
        var stale = Stay(call, "A", "2027-03-01T10:00:00Z", revision: 9);
        var unknown = Stay(JsonNode.Parse($$"""{"id":"{{Guid.NewGuid()}}","revision":1}""")!, "A", "2027-03-01T10:00:00Z");
        var badBerth = Stay(await Api.CreateCallAsync(), "Z", "2027-03-01T10:00:00Z");
        await AssertProblemAsync(await SaveAsync(Stays()), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await SaveAsync(Stays(stale, stale.DeepClone())), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await SaveAsync(Stays(stale, unknown, badBerth)), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await SaveAsync(Stays(stale, unknown)), HttpStatusCode.NotFound);
        await AssertProblemAsync(await SaveAsync(Stays(stale)), HttpStatusCode.Conflict);
        await AssertProblemAsync(await SaveAsync(Stays(Stay(call, "A", "2027-03-01T10:00:00Z"))), HttpStatusCode.UnprocessableEntity);
    }

    [Test]
    public async Task Stay_off_the_grid_and_after_48_hours_may_be_saved()
    {
        var call = await Api.CreateCallAsync(new { requestedArrival = "2027-02-01T00:00:00Z" });
        var answer = await SaveAsync(Stays(Stay(call, "A", "2027-03-01T10:01:30Z")));
        Assert.That(answer.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    private Task<HttpResponseMessage> SaveAsync(JsonNode stays) =>
        Api.Client.PutAsync("api/day-plan", Body(new JsonObject { ["stays"] = stays.DeepClone() }));

    private static JsonArray Stays(params JsonNode[] stays) => [.. stays.Select(stay => stay.DeepClone())];

    private static JsonObject Stay(JsonNode call, string berth, string arrival, int? revision = null) => new()
    {
        ["callId"] = call["id"]!.DeepClone(),
        ["berth"] = berth,
        ["arrival"] = arrival,
        ["expectedRevision"] = revision ?? call["revision"]!.GetValue<int>(),
    };
}

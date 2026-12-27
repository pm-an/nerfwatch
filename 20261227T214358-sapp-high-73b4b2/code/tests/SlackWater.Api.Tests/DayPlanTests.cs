using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiTest
{
    private static object Stay(JsonNode call, string berth, string arrival, int? revision = null) =>
        new { callId = Id(call), berth, arrival, expectedRevision = revision ?? call["revision"]!.GetValue<int>() };

    private Task<HttpResponseMessage> SaveAsync(params object[] stays) => Client.PutAsJsonAsync("/api/day-plan", new { stays });

    [Test]
    public async Task A_proposal_saves_nothing_until_it_is_accepted()
    {
        await CreateAsync(name: "Tern", priority: 2);
        await CreateAsync(name: "Gannet");

        var proposal = await GetAsync("/api/day-plan");
        Assert.That(await CountAsync("call_events"), Is.EqualTo(2));
        var saved = await ReadAsync(
            await Client.PutAsJsonAsync("/api/day-plan", new { stays = proposal["stays"] }), HttpStatusCode.OK);

        Assert.That(proposal["stays"]!.AsArray(), Has.Count.EqualTo(2));
        Assert.That(proposal["leftOut"]!.AsArray(), Is.Empty);
        Assert.That(Texts(saved["calls"]!, "id"), Is.EqualTo(Texts(proposal["stays"]!, "callId")));
        Assert.That(Texts(saved["calls"]!, "status"), Is.All.EqualTo("Planned"));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(4));
    }

    [Test]
    public async Task Two_planned_calls_may_swap_places()
    {
        var first = await PlannedAsync(await CreateAsync(), "C", "2027-03-01T06:00:00Z");
        var second = await PlannedAsync(await CreateAsync(), "A", "2027-03-01T07:00:00Z");

        var saved = await ReadAsync(
            await SaveAsync(Stay(first, "A", "2027-03-01T07:00:00Z"), Stay(second, "C", "2027-03-01T06:00:00Z")),
            HttpStatusCode.OK);

        Assert.That(Texts(saved["calls"]!, "plannedBerth"), Is.EqualTo((string[])["A", "C"]));
    }

    [Test]
    public async Task One_broken_stay_keeps_all_of_them_out()
    {
        var first = await CreateAsync();
        var second = await CreateAsync(draught: 6.4);

        var answer = await SaveAsync(Stay(first, "C", "2027-03-01T06:00:00Z"), Stay(second, "C", "2027-03-01T10:00:00Z"));
        var problem = await ReadAsync(answer, HttpStatusCode.UnprocessableEntity);

        Assert.That(Violations(problem), Is.EquivalentTo((string[])["channel.busy", "channel.depth"]));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(2));
    }

    [Test]
    public async Task Refusals_follow_the_order_of_checks()
    {
        var call = await CreateAsync();
        var stay = Stay(call, "C", "2027-03-01T06:00:00Z");
        var unknown = new { callId = Guid.NewGuid(), berth = "C", arrival = "2027-03-01T06:00:00Z", expectedRevision = 1 };

        await ReadAsync(await SaveAsync(), HttpStatusCode.BadRequest);
        await ReadAsync(await SaveAsync(stay, stay), HttpStatusCode.BadRequest);
        await ReadAsync(await SaveAsync(Stay(call, "Z", "2027-03-01T06:00:00Z")), HttpStatusCode.BadRequest);
        await ReadAsync(await SendAsync(HttpMethod.Put, "/api/day-plan", """{"stays":[null]}"""), HttpStatusCode.BadRequest);
        await ReadAsync(await SendAsync(HttpMethod.Put, "/api/day-plan", """{"stays":null}"""), HttpStatusCode.BadRequest);
        await ReadAsync(await SaveAsync(stay, unknown), HttpStatusCode.NotFound);
        await ReadAsync(await SaveAsync(Stay(call, "C", "2027-03-01T10:00:00Z", revision: 9)), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Nothing_to_plan_is_an_empty_proposal()
    {
        var proposal = await GetAsync("/api/day-plan");

        Assert.That(proposal.ToJsonString(), Is.EqualTo("""{"stays":[],"leftOut":[],"cost":0}"""));
    }
}

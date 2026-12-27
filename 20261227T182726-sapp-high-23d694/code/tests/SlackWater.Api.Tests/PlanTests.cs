using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;

namespace SlackWater.Api.Tests;

public sealed class PlanTests : HarbourFixture
{
    [Test]
    public async Task A_valid_plan_is_saved()
    {
        var call = await PlanAsync(await CreateCallAsync(), "A", "2027-03-01T11:00:00+01:00");

        Assert.That(
            (Text(call, "status"), Text(call, "plannedBerth"), Text(call, "plannedArrival"), call["revision"]!.GetValue<int>()),
            Is.EqualTo(("Planned", "A", "2027-03-01T10:00:00Z", 2)));
    }

    [Test]
    public async Task A_plan_names_every_rule_it_breaks_and_changes_nothing()
    {
        var id = await CreateCallAsync(NewCall(length: 100, draught: 6.4));

        var problem = await SendForAsync(
            HttpStatusCode.UnprocessableEntity, HttpMethod.Put, $"/api/calls/{id}/plan", NewPlan("B", "2027-03-01T10:00:00Z"));

        Assert.That(Texts(problem["violations"]!), Is.EquivalentTo(new[] { "berth.length", "channel.depth", "berth.depth" }));
        Assert.That(await HistoryAsync(id), Is.EqualTo(new[] { "Created" }));
    }

    [Test]
    public async Task Input_is_judged_before_the_call_the_revision_and_the_rules()
    {
        var id = await CreateCallAsync(NewCall(length: 500));
        var unknown = Guid.NewGuid();

        await SendForAsync(HttpStatusCode.BadRequest, HttpMethod.Put, $"/api/calls/{unknown}/plan", NewPlan("Z", "2027-03-01T10:00:00Z", 9));
        await SendForAsync(HttpStatusCode.NotFound, HttpMethod.Put, $"/api/calls/{unknown}/plan", NewPlan("A", "2027-03-01T10:00:00Z", 9));
        await SendForAsync(HttpStatusCode.Conflict, HttpMethod.Put, $"/api/calls/{id}/plan", NewPlan("A", "2027-03-01T10:00:00Z", 9));
        await SendForAsync(HttpStatusCode.UnprocessableEntity, HttpMethod.Put, $"/api/calls/{id}/plan", NewPlan("A", "2027-03-01T10:00:00Z"));
    }

    [Test]
    public async Task A_ship_may_move_a_little_from_its_own_plan()
    {
        var id = await CreateCallAsync();
        await PlanAsync(id, "A", "2027-03-01T10:00:00Z");

        var moved = await PlanAsync(id, "A", "2027-03-01T10:10:00Z", 2);

        Assert.That(Text(moved, "plannedArrival"), Is.EqualTo("2027-03-01T10:10:00Z"));
    }

    [Test]
    public async Task Of_many_requests_for_the_same_water_one_succeeds()
    {
        var ids = new List<string>();
        for (var i = 0; i < 6; i++)
        {
            ids.Add(await CreateCallAsync());
        }

        var answers = await Task.WhenAll(ids.Select(id =>
            SendAsync(HttpMethod.Put, $"/api/calls/{id}/plan", NewPlan("A", "2027-03-01T10:00:00Z"))));

        Assert.That(answers.Count(answer => answer.Status == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.Status == HttpStatusCode.UnprocessableEntity), Is.EqualTo(5));
    }

    [Test]
    public async Task Of_two_changes_from_the_same_revision_one_succeeds()
    {
        var id = await CreateCallAsync();

        var answers = await Task.WhenAll(
            SendAsync(HttpMethod.Put, $"/api/calls/{id}/plan", NewPlan("A", "2027-03-01T10:00:00Z")),
            SendAsync(HttpMethod.Put, $"/api/calls/{id}/plan", NewPlan("C", "2027-03-01T10:00:00Z")));

        Assert.That(answers.Select(answer => answer.Status), Is.EquivalentTo(new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }));
    }

    [Test]
    public async Task Every_change_writes_one_event_and_one_outbox_message()
    {
        var (first, second) = (await CreateCallAsync(), await CreateCallAsync());
        await PlanAsync(first, "A", "2027-03-01T10:00:00Z");
        await SendForAsync(HttpStatusCode.Conflict, HttpMethod.Put, $"/api/calls/{first}/plan", NewPlan("A", "2027-03-01T10:00:00Z"));
        await SendForAsync(HttpStatusCode.OK, HttpMethod.Post, $"/api/calls/{second}/cancel", new JsonObject { ["expectedRevision"] = 1 });

        var (events, messages) = await Harbour.QueryAsync(async db =>
            (await db.CallEvents.CountAsync(), await db.OutboxMessages.OrderBy(message => message.Id).Select(message => message.Payload).ToListAsync()));

        Assert.That((events, messages.Count), Is.EqualTo((4, 4)));
        Assert.That(messages.Select(payload => Text(JsonNode.Parse(payload)!, "callId")), Is.EqualTo(new[] { first, second, first, second }));
    }
}

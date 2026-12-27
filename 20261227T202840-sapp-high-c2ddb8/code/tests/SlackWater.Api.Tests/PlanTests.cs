using System.Net;
using System.Net.Http.Json;

namespace SlackWater.Api.Tests;

internal sealed class PlanTests : ApiTest
{
    private static readonly string[] TooShallow = ["channel.depth", "berth.depth"];
    private static readonly string[] Taken = ["berth.occupied", "channel.busy"];

    [Test]
    public async Task A_valid_plan_is_saved()
    {
        var call = await PlannedAsync("A", "2027-03-01T10:00:00+02:00", NewCall());

        using (Assert.EnterMultipleScope())
        {
            Assert.That((string)call["status"]!, Is.EqualTo("Planned"));
            Assert.That((string)call["plannedBerth"]!, Is.EqualTo("A"));
            Assert.That((string)call["plannedArrival"]!, Is.EqualTo(Morning));
            Assert.That((int)call["revision"]!, Is.EqualTo(2));
        }
    }

    [Test]
    public async Task A_plan_that_breaks_rules_names_them_and_changes_nothing()
    {
        var call = await CreateAsync(NewCall(draught: 6.4));

        var problem = await ReadAsync(await PutPlanAsync(call, "B", "2027-03-01T12:00:00Z"), HttpStatusCode.UnprocessableEntity);

        Assert.That(Violations(problem), Is.EquivalentTo(TooShallow));
        Assert.That((int)(await OnBoardAsync(call))["revision"]!, Is.EqualTo(1));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(1));
    }

    [Test]
    public async Task Another_planned_ship_is_in_the_way()
    {
        await PlannedAsync("A", Morning, NewCall());

        var problem = await ReadAsync(await PutPlanAsync(await CreateAsync(NewCall()), "A", Morning), HttpStatusCode.UnprocessableEntity);

        Assert.That(Violations(problem), Is.EquivalentTo(Taken));
    }

    [Test]
    public async Task Checks_run_from_input_to_id_to_revision_to_rules()
    {
        var call = await CreateAsync(NewCall());
        var unknown = $"/api/calls/{Guid.NewGuid()}/plan";

        await ReadAsync(await Client.PutAsJsonAsync(unknown, Plan("Z", Morning, 7)), HttpStatusCode.BadRequest);
        await ReadAsync(await Client.PutAsJsonAsync(unknown, Plan("A", Morning, 7)), HttpStatusCode.NotFound);
        call["revision"] = 7;
        await ReadAsync(await PutPlanAsync(call, "A", "2030-01-01T00:00:00Z"), HttpStatusCode.Conflict);
        call["revision"] = 1;
        await ReadAsync(await PutPlanAsync(call, "A", "2030-01-01T00:00:00Z"), HttpStatusCode.UnprocessableEntity);
    }

    [Test]
    public async Task Requests_for_the_same_slot_never_both_succeed()
    {
        var calls = new List<System.Text.Json.Nodes.JsonNode>();
        for (var ship = 0; ship < 8; ship++)
        {
            calls.Add(await CreateAsync(NewCall($"Ship {ship}")));
        }

        // Half of them want the same berth, the other half only the same time in the channel.
        var answers = await Task.WhenAll(calls.Select((call, index) => PutPlanAsync(call, index % 2 == 0 ? "A" : "C", Morning)));

        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(7));
    }

    [Test]
    public async Task Of_two_plans_for_one_revision_one_is_a_conflict()
    {
        var call = await CreateAsync(NewCall());

        var answers = await Task.WhenAll(PutPlanAsync(call, "A", Morning), PutPlanAsync(call, "C", Evening));

        Assert.That(
            answers.Select(answer => answer.StatusCode),
            Is.EquivalentTo(new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }));
    }
}

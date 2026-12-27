using System.Net.Http.Json;
using System.Text.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiFixture
{
    [Test]
    public async Task A_new_call_waits_with_revision_1_and_priority_1()
    {
        var response = await Api.Client.PostAsJsonAsync("/api/calls", new
        {
            vesselName = "Aurora",
            length = 80.5,
            draught = 6.4,
            needsShorePower = true,
            requestedArrival = "2027-03-01T12:00:00+02:00",
            stayMinutes = 180,
        });

        var call = await response.ReadAsync(201);
        Assert.Multiple(() =>
        {
            Assert.That(call.Text("status"), Is.EqualTo("Waiting"));
            Assert.That(call.GetProperty("revision").GetInt32(), Is.EqualTo(1));
            Assert.That(call.GetProperty("priority").GetInt32(), Is.EqualTo(1));
            Assert.That(call.GetProperty("length").GetDouble(), Is.EqualTo(80.5));
            Assert.That(call.Text("requestedArrival"), Is.EqualTo("2027-03-01T10:00:00Z"));
            Assert.That(call.GetProperty("plannedBerth").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(call.GetProperty("plannedArrival").ValueKind, Is.EqualTo(JsonValueKind.Null));
        });
    }

    [Test]
    public async Task The_suggestion_is_the_first_slot_that_fits()
    {
        var call = await Api.CreateCallAsync(arrival: "2027-03-01T10:00:00Z", draught: 6.4);

        var slot = (await Api.GetAsync($"/api/calls/{call.Id()}/suggestion")).GetProperty("slot");

        Assert.Multiple(() =>
        {
            Assert.That(slot.Text("berth"), Is.EqualTo("B"));
            Assert.That(slot.Text("arrival"), Is.EqualTo("2027-03-01T16:45:00Z"));
        });
    }

    [Test]
    public async Task The_suggestion_is_null_when_nothing_fits()
    {
        var call = await Api.CreateCallAsync(arrival: "2027-03-01T10:00:00Z", draught: 6.4, stay: 300);

        var suggestion = await Api.GetAsync($"/api/calls/{call.Id()}/suggestion");

        Assert.That(suggestion.GetProperty("slot").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [Test]
    public async Task The_suggestion_avoids_planned_ships_and_closures()
    {
        var planned = await Api.CreateCallAsync("Borealis");
        await (await Api.PlanAsync(planned, "C", "2027-03-01T08:00:00Z")).ReadAsync(200);
        await (await Api.CloseAsync("2027-03-01T08:00:00Z", "2027-03-01T08:30:00Z")).ReadAsync(201);
        var call = await Api.CreateCallAsync(stay: 480);

        var slot = (await Api.GetAsync($"/api/calls/{call.Id()}/suggestion")).GetProperty("slot");

        Assert.That(slot.Text("arrival"), Is.EqualTo("2027-03-01T09:30:00Z"));
    }

    [Test]
    public async Task Planning_saves_the_stay_with_a_new_revision()
    {
        var call = await Api.CreateCallAsync();

        var planned = await (await Api.PlanAsync(call, "B", "2027-03-01T10:15:00+02:00")).ReadAsync(200);

        Assert.Multiple(() =>
        {
            Assert.That(planned.Text("status"), Is.EqualTo("Planned"));
            Assert.That(planned.Text("plannedBerth"), Is.EqualTo("B"));
            Assert.That(planned.Text("plannedArrival"), Is.EqualTo("2027-03-01T08:15:00Z"));
            Assert.That(planned.GetProperty("revision").GetInt32(), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task A_plan_that_breaks_rules_lists_their_codes_and_changes_nothing()
    {
        var call = await Api.CreateCallAsync(draught: 6.4, length: 100);

        var problem = await (await Api.PlanAsync(call, "B", "2027-03-01T13:00:00Z")).ReadAsync(422);

        Assert.That(
            problem.GetProperty("violations").Texts(),
            Is.EquivalentTo((string[])["berth.length", "channel.depth", "berth.depth"]));
        var unchanged = (await Api.GetBoardAsync()).GetProperty("calls")[0];
        Assert.That(unchanged.GetRawText(), Is.EqualTo(call.GetRawText()));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(1));
    }

    [Test]
    public async Task Checks_come_in_the_order_input_call_revision_rules()
    {
        var call = await Api.CreateCallAsync(draught: 50);
        var unknown = JsonDocument.Parse($$"""{ "id": "{{Guid.NewGuid()}}", "revision": 1 }""").RootElement;

        await (await Api.PlanAsync(unknown, "X", "2027-03-01T08:00:00Z")).ReadAsync(400);
        await (await Api.PlanAsync(unknown, "B", "2027-03-01T08:00:00Z")).ReadAsync(404);
        await (await Api.PlanAsync(call, "B", "2027-03-01T08:00:00Z", revision: 7)).ReadAsync(409);
        await (await Api.PlanAsync(call, "B", "2027-03-01T08:00:00Z")).ReadAsync(422);
    }

    [Test]
    public async Task A_cancelled_call_can_not_be_changed_any_more()
    {
        var call = await (await Api.CancelAsync(await Api.CreateCallAsync())).ReadAsync(200);

        Assert.That(call.Text("status"), Is.EqualTo("Cancelled"));
        await (await Api.PlanAsync(call, "B", "2027-03-01T08:00:00Z")).ReadAsync(409);
        await (await Api.CancelAsync(call)).ReadAsync(409);
        Assert.That((await Api.GetBoardAsync()).GetProperty("calls").GetArrayLength(), Is.Zero);
    }

    [Test]
    public async Task Cancelling_frees_the_berth()
    {
        var first = await (await Api.PlanAsync(await Api.CreateCallAsync(), "B", "2027-03-01T08:00:00Z")).ReadAsync(200);
        var second = await Api.CreateCallAsync("Borealis");
        await (await Api.PlanAsync(second, "B", "2027-03-01T08:00:00Z")).ReadAsync(422);

        await (await Api.CancelAsync(first)).ReadAsync(200);

        await (await Api.PlanAsync(second, "B", "2027-03-01T08:00:00Z")).ReadAsync(200);
    }

    [Test]
    public async Task Every_change_writes_one_event_and_one_outbox_message()
    {
        var call = await Api.CreateCallAsync();
        call = await (await Api.PlanAsync(call, "B", "2027-03-01T08:00:00Z")).ReadAsync(200);
        call = await (await Api.PlanAsync(call, "A", "2027-03-01T08:00:00Z")).ReadAsync(200);
        await (await Api.CloseAsync("2027-03-01T07:00:00Z", "2027-03-01T07:10:00Z")).ReadAsync(201);
        call = (await Api.GetBoardAsync()).GetProperty("calls")[0];
        await (await Api.CancelAsync(call)).ReadAsync(200);

        var history = await Api.GetAsync($"/api/calls/{call.Id()}/history");

        Assert.That(history.Texts("kind"), Is.EqualTo((string[])["Cancelled", "ClosureAffected", "Replanned", "Planned", "Created"]));
        Assert.That(history.Texts("details"), Has.All.Not.Empty);
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(5));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(5));
    }

    [Test]
    public async Task Of_plans_that_compete_for_one_place_only_one_is_saved()
    {
        var calls = new List<JsonElement>();
        for (var index = 0; index < 8; index++)
        {
            calls.Add(await Api.CreateCallAsync($"Ship {index}"));
        }

        var answers = await Task.WhenAll(calls.Select((call, index) =>
            Api.PlanAsync(call, index % 2 == 0 ? "A" : "C", "2027-03-01T08:00:00Z")));

        Assert.That(answers.Select(answer => (int)answer.StatusCode).Order(), Is.EqualTo((int[])[200, 422, 422, 422, 422, 422, 422, 422]));
    }

    [Test]
    public async Task Of_two_changes_from_one_revision_only_one_is_saved()
    {
        var call = await Api.CreateCallAsync();

        var answers = await Task.WhenAll(
            Api.PlanAsync(call, "A", "2027-03-01T08:00:00Z"), Api.PlanAsync(call, "C", "2027-03-01T09:00:00Z"), Api.CancelAsync(call));

        Assert.That(answers.Select(answer => (int)answer.StatusCode).Order(), Is.EqualTo((int[])[200, 409, 409]));
    }
}

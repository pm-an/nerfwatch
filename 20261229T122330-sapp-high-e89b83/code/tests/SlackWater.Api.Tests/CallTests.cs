using System.Net;
using System.Text.Json;
using static SlackWater.Api.Tests.HarbourApi;
using static SlackWater.Api.Tests.Lists;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTest
{
    private const string Afternoon = "2027-03-01T14:00:00Z";

    [Test]
    public async Task A_new_call_waits_with_priority_1_and_its_times_in_UTC()
    {
        var call = await Api.CreateCallAsync(Ship("Alba", "2027-03-01T10:30:00+02:30"));

        Assert.Multiple(() =>
        {
            Assert.That(call.Text("vesselName"), Is.EqualTo("Alba"));
            Assert.That(call.Text("requestedArrival"), Is.EqualTo(MorningArrival));
            Assert.That(call.Text("status"), Is.EqualTo("Waiting"));
            Assert.That(call.Number("priority"), Is.EqualTo(1));
            Assert.That(call.Number("revision"), Is.EqualTo(1));
            Assert.That(call.Number("stayMinutes"), Is.EqualTo(180));
            Assert.That(call.GetProperty("plannedBerth").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(call.GetProperty("plannedArrival").ValueKind, Is.EqualTo(JsonValueKind.Null));
        });
    }

    [TestCase("vesselName", "")]
    [TestCase("vesselName", null)]
    [TestCase("vesselName", "Al\0ba")]
    [TestCase("length", 0)]
    [TestCase("length", "80")]
    [TestCase("draught", -1)]
    [TestCase("stayMinutes", 29)]
    [TestCase("stayMinutes", 20161)]
    [TestCase("stayMinutes", 60.5)]
    [TestCase("priority", 0)]
    [TestCase("priority", 6)]
    [TestCase("needsShorePower", null)]
    [TestCase("requestedArrival", "tomorrow")]
    [TestCase("requestedArrival", "0001-01-01T00:00:00+14:00")]
    public async Task Invalid_input_is_refused(string field, object? value)
    {
        var response = await Api.SendAsync(HttpMethod.Post, "/api/calls", JsonSerializer.Serialize(Ship("Alba", changes: (field, value))));

        await ReadProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.That(await Api.CountAsync("calls"), Is.Zero);
    }

    [Test]
    public async Task Every_field_but_the_priority_is_required()
    {
        foreach (var field in Ship("Alba").Keys)
        {
            var ship = Ship("Alba");
            ship.Remove(field);

            await ReadProblemAsync(await Api.SendAsync(HttpMethod.Post, "/api/calls", JsonSerializer.Serialize(ship)), HttpStatusCode.BadRequest);
        }
    }

    [TestCase(100, HttpStatusCode.Created)]
    [TestCase(101, HttpStatusCode.BadRequest)]
    public async Task A_vessel_name_has_at_most_100_characters(int length, HttpStatusCode expected)
    {
        using var response = await Api.SendAsync(HttpMethod.Post, "/api/calls", JsonSerializer.Serialize(Ship(new string('x', length))));

        Assert.That(response.StatusCode, Is.EqualTo(expected));
    }

    [Test]
    public async Task The_suggestion_is_the_first_slot_the_tide_allows()
    {
        var fits = await Api.CreateCallAsync(Ship("Alba", "2027-03-01T10:00:00Z", 180, ("draught", 6.4)));
        var tooLong = await Api.CreateCallAsync(Ship("Brita", "2027-03-01T10:00:00Z", 300, ("draught", 6.4)));

        var slot = (await Api.GetAsync($"/api/calls/{fits.Id()}/suggestion")).GetProperty("slot");
        var none = (await Api.GetAsync($"/api/calls/{tooLong.Id()}/suggestion")).GetProperty("slot");

        Assert.That((slot.Text("berth"), slot.Text("arrival")), Is.EqualTo(("B", "2027-03-01T16:45:00Z")));
        Assert.That(none.ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [Test]
    public async Task A_plan_is_saved_with_a_new_revision_and_can_be_moved()
    {
        var call = await Api.CreateCallAsync(Ship("Alba"));

        var planned = await ReadAsync(await Api.PlanAsync(call.Id(), "A", MorningArrival, 1));
        var moved = await ReadAsync(await Api.PlanAsync(call.Id(), "A", "2027-03-01T08:30:00Z", 2));

        Assert.That((planned.Text("status"), planned.Text("plannedBerth"), planned.Text("plannedArrival"), planned.Number("revision")),
            Is.EqualTo(("Planned", "A", MorningArrival, 2)));
        Assert.That((moved.Text("plannedArrival"), moved.Number("revision")), Is.EqualTo(("2027-03-01T08:30:00Z", 3)));
    }

    [Test]
    public async Task A_plan_that_breaks_rules_names_them_all_and_changes_nothing()
    {
        await Api.PlannedCallAsync("Alba", "B", MorningArrival);
        var call = await Api.CreateCallAsync(Ship("Brita", changes: [("length", 100), ("needsShorePower", true)]));

        var problem = await ReadProblemAsync(await Api.PlanAsync(call.Id(), "B", MorningArrival, 1), HttpStatusCode.UnprocessableEntity);

        Assert.That(problem.Texts("violations"), InAnyOrder("berth.length", "berth.power", "berth.occupied", "channel.busy"));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(3));
        Assert.That((await Api.BoardAsync()).Texts("calls", "status"), InAnyOrder("Planned", "Waiting"));
    }

    [Test]
    public async Task The_checks_of_a_plan_come_in_a_fixed_order()
    {
        var call = await Api.CreateCallAsync(Ship("Alba", changes: ("length", 500)));
        var unknown = Guid.NewGuid().ToString();

        await ReadProblemAsync(await Api.PlanAsync(unknown, "Z", MorningArrival, 9), HttpStatusCode.BadRequest);
        await ReadProblemAsync(await Api.PlanAsync(unknown, "A", MorningArrival, 9), HttpStatusCode.NotFound);
        await ReadProblemAsync(await Api.PlanAsync(call.Id(), "A", MorningArrival, 9), HttpStatusCode.Conflict);
        await ReadProblemAsync(await Api.PlanAsync(call.Id(), "A", MorningArrival, 1), HttpStatusCode.UnprocessableEntity);
    }

    [TestCase("0001-01-01T00:00:00Z")]
    [TestCase("9999-12-31T23:59:59.9999999Z")]
    public async Task An_arrival_at_the_edge_of_time_has_no_known_tide(string arrival)
    {
        var call = await Api.CreateCallAsync(Ship("Alba"));

        var problem = await ReadProblemAsync(await Api.PlanAsync(call.Id(), "A", arrival, 1), HttpStatusCode.UnprocessableEntity);

        Assert.That(problem.Texts("violations"), InOrder("tide.unknown"));
    }

    [Test]
    public async Task A_cancelled_call_frees_its_place_and_stays_cancelled()
    {
        var first = await Api.PlannedCallAsync("Alba", "A", MorningArrival);
        var second = await Api.CreateCallAsync(Ship("Brita"));

        await ReadProblemAsync(await Api.CancelAsync(first.Id(), 1), HttpStatusCode.Conflict);
        var cancelled = await ReadAsync(await Api.CancelAsync(first.Id(), 2));

        Assert.That((cancelled.Text("status"), cancelled.Number("revision")), Is.EqualTo(("Cancelled", 3)));
        await ReadProblemAsync(await Api.CancelAsync(first.Id(), 3), HttpStatusCode.Conflict);
        await ReadProblemAsync(await Api.PlanAsync(first.Id(), "A", Afternoon, 3), HttpStatusCode.Conflict);
        await ReadAsync(await Api.PlanAsync(second.Id(), "A", MorningArrival, 1));
    }

    [Test]
    public async Task Of_many_requests_for_one_berth_exactly_one_succeeds()
    {
        var calls = new List<string>();
        for (var ship = 0; ship < 8; ship++)
        {
            calls.Add((await Api.CreateCallAsync(Ship($"Ship {ship}"))).Id());
        }

        var answers = await Task.WhenAll(calls.Select(call => Api.PlanAsync(call, "A", MorningArrival, 1)));

        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(7));
    }

    [Test]
    public async Task Of_many_changes_to_one_revision_exactly_one_succeeds()
    {
        var call = await Api.CreateCallAsync(Ship("Alba"));

        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(step => step % 2 == 0
            ? Api.PlanAsync(call.Id(), "A", $"2027-03-01T08:1{step}:00Z", 1)
            : Api.CancelAsync(call.Id(), 1)));

        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.Conflict), Is.EqualTo(7));
    }

    [Test]
    public async Task Every_change_writes_one_event_and_one_outbox_message()
    {
        var call = await Api.PlannedCallAsync("Alba", "A", MorningArrival);
        await ReadAsync(await Api.PlanAsync(call.Id(), "A", "2027-03-01T08:30:00Z", 2));
        await ReadAsync(await Api.CloseAsync("2027-03-01T08:00Z", "2027-03-01T08:15Z"), HttpStatusCode.Created);
        await ReadAsync(await Api.PlanAsync(call.Id(), "C", Afternoon, 4));
        await ReadAsync(await Api.CancelAsync(call.Id(), 5));

        var history = await Api.GetAsync($"/api/calls/{call.Id()}/history");

        Assert.That(history.EnumerateArray().Select(change => change.Text("kind")),
            InOrder("Cancelled", "Replanned", "ClosureAffected", "Replanned", "Planned", "Created"));
        Assert.That(history.EnumerateArray().Select(change => change.Text("details")), Has.All.Not.Empty);
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(6));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(6));
    }

    [TestCase("suggestion")]
    [TestCase("history")]
    public async Task An_unknown_call_is_not_found(string part) =>
        await ReadProblemAsync(await Api.Client.GetAsync($"/api/calls/{Guid.NewGuid()}/{part}"), HttpStatusCode.NotFound);
}

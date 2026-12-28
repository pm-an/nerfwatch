using System.Net;
using System.Net.Http.Json;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTests
{
    [Test]
    public async Task A_new_call_waits_and_answers_in_utc()
    {
        var call = await CreateAsync(NewCall("2027-03-01T12:00:00.1234567+02:00"));

        Assert.That(Guid.TryParse(IdOf(call), out _), Is.True);
        Assert.That(Text(call, "status"), Is.EqualTo("Waiting"));
        Assert.That(Text(call, "requestedArrival"), Is.EqualTo("2027-03-01T10:00:00.123456Z"));
        Assert.That(Text(call, "plannedBerth"), Is.Empty);
        Assert.That(Text(call, "revision"), Is.EqualTo("1"));
        Assert.That(await GetKindsAsync(call), Is.EqualTo("Created"));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(1));
    }

    [Test]
    public async Task Priority_is_1_when_it_is_not_given()
    {
        var call = await CreateAsync(new
        {
            vesselName = "Aurora",
            length = 80,
            draught = 6.4,
            needsShorePower = false,
            requestedArrival = "2027-03-01T10:00:00Z",
            stayMinutes = 30,
        });

        Assert.That(Text(call, "priority"), Is.EqualTo("1"));
    }

    [TestCase("vesselName", "")]
    [TestCase("vesselName", null)]
    [TestCase("vesselName", "nul\0")]
    [TestCase("length", 0)]
    [TestCase("draught", -1)]
    [TestCase("stayMinutes", 29)]
    [TestCase("stayMinutes", 20161)]
    [TestCase("stayMinutes", 30.5)]
    [TestCase("priority", 0)]
    [TestCase("priority", 6)]
    [TestCase("needsShorePower", null)]
    [TestCase("requestedArrival", "tomorrow")]
    [TestCase("requestedArrival", "0001-01-01T00:00:00Z")]
    [TestCase("requestedArrival", "9999-12-31T23:59:59Z")]
    public async Task Invalid_input_is_refused(string field, object? value)
    {
        var call = new Dictionary<string, object?>
        {
            ["vesselName"] = "Aurora",
            ["length"] = 80,
            ["draught"] = 6.4,
            ["needsShorePower"] = false,
            ["requestedArrival"] = "2027-03-01T10:00:00Z",
            ["stayMinutes"] = 180,
            ["priority"] = 3,
        };
        call[field] = value;
        await ReadProblemAsync(await Client.PostAsJsonAsync("/api/calls", call), HttpStatusCode.BadRequest);

        call.Remove(field);
        var withoutField = await Client.PostAsJsonAsync("/api/calls", call);

        Assert.That(withoutField.StatusCode, Is.EqualTo(field == "priority" ? HttpStatusCode.Created : HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task A_name_of_100_characters_is_the_longest()
    {
        await CreateAsync(NewCall("2027-03-01T10:00:00Z", name: new string('x', 100)));

        var tooLong = await Client.PostAsJsonAsync("/api/calls", NewCall("2027-03-01T10:00:00Z", name: new string('x', 101)));

        await ReadProblemAsync(tooLong, HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task The_suggestion_is_the_first_slot_that_fits()
    {
        var call = await CreateAsync(NewCall("2027-03-01T10:00:00Z"));

        var slot = (await GetAsync($"/api/calls/{IdOf(call)}/suggestion")).GetProperty("slot");

        Assert.That(Text(slot, "berth"), Is.EqualTo("B"));
        Assert.That(Text(slot, "arrival"), Is.EqualTo("2027-03-01T16:45:00Z"));
    }

    [Test]
    public async Task The_suggestion_is_null_when_nothing_fits()
    {
        var call = await CreateAsync(NewCall("2027-03-01T10:00:00Z", stayMinutes: 300));

        var suggestion = await GetAsync($"/api/calls/{IdOf(call)}/suggestion");

        Assert.That(Text(suggestion, "slot"), Is.Empty);
    }

    [Test]
    public async Task The_suggestion_keeps_clear_of_ships_that_are_planned()
    {
        await PlanAsync(await CreateSmallAsync("2027-03-01T06:00:00Z"), "B", "2027-03-01T06:00:00Z");
        var second = await CreateSmallAsync("2027-03-01T06:00:00Z");

        var slot = (await GetAsync($"/api/calls/{IdOf(second)}/suggestion")).GetProperty("slot");

        // It can follow the first ship through the channel, but berth B needs its turnaround until 07:30.
        Assert.That(Text(slot, "berth"), Is.EqualTo("A"));
        Assert.That(Text(slot, "arrival"), Is.EqualTo("2027-03-01T07:00:00Z"));
    }

    [Test]
    public async Task Planning_and_planning_again_each_leave_one_event_and_one_message()
    {
        var call = await CreateSmallAsync("2027-03-01T06:00:00Z");

        var planned = await PlanAsync(call, "B", "2027-03-01T06:00:00Z");
        var moved = await PlanAsync(planned, "B", "2027-03-01T06:10:00Z");

        Assert.That(Text(planned, "status"), Is.EqualTo("Planned"));
        Assert.That(Text(moved, "plannedArrival"), Is.EqualTo("2027-03-01T06:10:00Z"));
        Assert.That(Text(moved, "revision"), Is.EqualTo("3"));
        Assert.That(await GetKindsAsync(call), Is.EqualTo("Replanned, Planned, Created"));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(3));
    }

    [Test]
    public async Task A_plan_that_breaks_rules_names_all_of_them_and_changes_nothing()
    {
        var call = await CreateAsync(NewCall("2027-03-01T12:00:00Z"));

        var violations = await ReadViolationsAsync(await PutPlanAsync(call, "B", "2027-03-01T12:00:00Z"));

        Assert.That(violations, Is.EqualTo("berth.depth, channel.depth"));
        Assert.That(await GetKindsAsync(call), Is.EqualTo("Created"));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(1));
    }

    [Test]
    public async Task Checks_run_from_input_to_id_to_revision_to_rules()
    {
        var call = await CreateAsync(NewCall("2027-03-01T12:00:00Z"));
        var unknown = $"/api/calls/{Guid.NewGuid()}/plan";
        var known = $"/api/calls/{IdOf(call)}/plan";
        const string shallow = "2027-03-01T12:00:00Z";

        var invalid = await Client.PutAsJsonAsync(unknown, new { berth = "Q", arrival = shallow, expectedRevision = 9 });
        var missing = await Client.PutAsJsonAsync(unknown, new { berth = "B", arrival = shallow, expectedRevision = 9 });
        var stale = await Client.PutAsJsonAsync(known, new { berth = "B", arrival = shallow, expectedRevision = 9 });
        var broken = await Client.PutAsJsonAsync(known, new { berth = "B", arrival = shallow, expectedRevision = 1 });

        await ReadProblemAsync(invalid, HttpStatusCode.BadRequest);
        await ReadProblemAsync(missing, HttpStatusCode.NotFound);
        await ReadProblemAsync(stale, HttpStatusCode.Conflict);
        await ReadProblemAsync(broken, HttpStatusCode.UnprocessableEntity);
    }

    [Test]
    public async Task Of_two_requests_for_the_same_water_only_one_succeeds()
    {
        var calls = await Task.WhenAll(Enumerable.Range(0, 8).Select(index => CreateSmallAsync("2027-03-01T06:00:00Z", $"Tern {index}")));

        var answers = await Task.WhenAll(calls.Select(call => PutPlanAsync(call, "B", "2027-03-01T06:00:00Z")));

        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(7));
    }

    [Test]
    public async Task Of_two_changes_to_the_same_revision_only_one_succeeds()
    {
        var call = await CreateSmallAsync("2027-03-01T06:00:00Z");

        var answers = await Task.WhenAll(
            PutPlanAsync(call, "B", "2027-03-01T06:00:00Z"),
            PutPlanAsync(call, "A", "2027-03-01T06:30:00Z"),
            CancelAsync(call));

        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.Conflict), Is.EqualTo(2));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(2));
    }

    [Test]
    public async Task A_cancelled_call_frees_its_place_and_cannot_change_any_more()
    {
        var planned = await PlanAsync(await CreateSmallAsync("2027-03-01T06:00:00Z"), "B", "2027-03-01T06:00:00Z");

        var cancelled = await ReadAsync(await CancelAsync(planned), HttpStatusCode.OK);

        Assert.That(Text(cancelled, "status"), Is.EqualTo("Cancelled"));
        Assert.That(await GetKindsAsync(planned), Is.EqualTo("Cancelled, Planned, Created"));
        await ReadProblemAsync(await CancelAsync(cancelled), HttpStatusCode.Conflict);
        await ReadProblemAsync(await PutPlanAsync(cancelled, "B", "2027-03-01T06:00:00Z"), HttpStatusCode.Conflict);
        await PlanAsync(await CreateSmallAsync("2027-03-01T06:00:00Z"), "B", "2027-03-01T06:00:00Z");
    }

    [TestCase("suggestion")]
    [TestCase("history")]
    public async Task An_unknown_id_is_not_found(string resource) =>
        await ReadProblemAsync(await Client.GetAsync($"/api/calls/{Guid.NewGuid()}/{resource}"), HttpStatusCode.NotFound);

    private Task<HttpResponseMessage> CancelAsync(System.Text.Json.JsonElement call) =>
        Client.PostAsJsonAsync($"/api/calls/{IdOf(call)}/cancel", new { expectedRevision = call.GetProperty("revision").GetInt32() });
}

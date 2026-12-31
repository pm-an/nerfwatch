using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTest
{
    [Test]
    public async Task A_new_call_waits_and_answers_in_utc()
    {
        var call = await CreateAsync(new
        {
            vesselName = "Vega",
            length = 80.5,
            draught = 6.4,
            needsShorePower = true,
            requestedArrival = "2027-03-01T12:00:00+02:00",
            stayMinutes = 180,
        });

        call.AsObject().Remove("id", out var id);
        Assert.Multiple(() =>
        {
            Assert.That(Guid.TryParse((string?)id, out _), Is.True);
            Assert.That(call.ToJsonString(), Is.EqualTo(
                """{"vesselName":"Vega","length":80.5,"draught":6.4,"needsShorePower":true,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":180,"priority":1,"status":"Waiting","plannedBerth":null,"plannedArrival":null,"revision":1}"""));
        });
        await AssertRecordedChangesAsync(1);
    }

    [TestCase("vesselName", "\"\"")]
    [TestCase("vesselName", "null")]
    [TestCase("vesselName", "\"a\\u0000b\"")]
    [TestCase("vesselName", "\"\\ud800\"")]
    [TestCase("length", "0")]
    [TestCase("length", "1e400")]
    [TestCase("length", "\"80\"")]
    [TestCase("draught", "-1")]
    [TestCase("stayMinutes", "29")]
    [TestCase("stayMinutes", "20161")]
    [TestCase("stayMinutes", "60.5")]
    [TestCase("priority", "0")]
    [TestCase("priority", "6")]
    [TestCase("priority", "null")]
    [TestCase("requestedArrival", "\"tomorrow\"")]
    [TestCase("requestedArrival", "\"2027-02-30T10:00:00Z\"")]
    [TestCase("requestedArrival", "\"0001-01-01T00:00:00+05:00\"")]
    [TestCase("requestedArrival", "12")]
    public async Task Wrong_input_is_refused_and_saves_nothing(string field, string value)
    {
        var ship = JsonNode.Parse(Json(Ship()))!.AsObject();
        var body = $"{{\"{field}\":{value},{ship.Where(entry => entry.Key != field).Select(entry => $"\"{entry.Key}\":{entry.Value!.ToJsonString()}").Aggregate((one, other) => $"{one},{other}")}}}";

        await AssertProblemAsync(await SendAsync(HttpMethod.Post, "/api/calls", body), HttpStatusCode.BadRequest);
        await AssertRecordedChangesAsync(0);
    }

    [TestCase("vesselName")]
    [TestCase("length")]
    [TestCase("draught")]
    [TestCase("needsShorePower")]
    [TestCase("requestedArrival")]
    [TestCase("stayMinutes")]
    public async Task A_missing_field_is_refused(string field)
    {
        var ship = JsonNode.Parse(Json(Ship()))!.AsObject();
        ship.Remove(field);

        await AssertProblemAsync(await SendAsync(HttpMethod.Post, "/api/calls", ship.ToJsonString()), HttpStatusCode.BadRequest);
    }

    [TestCase(100, HttpStatusCode.Created)]
    [TestCase(101, HttpStatusCode.BadRequest)]
    public async Task A_name_has_at_most_a_hundred_characters(int length, HttpStatusCode expected) =>
        await ReadAsync(await Client.PostAsJsonAsync("/api/calls", Ship(new string('x', length))), expected);

    [Test]
    public async Task The_suggestion_is_the_first_valid_slot()
    {
        var call = await CreateAsync(Ship());

        var answer = await GetAsync($"/api/calls/{call["id"]}/suggestion");

        Assert.That(answer.ToJsonString(), Is.EqualTo("""{"slot":{"berth":"B","arrival":"2027-03-01T16:45:00Z"}}"""));
    }

    [Test]
    public async Task The_suggestion_is_null_when_nothing_fits()
    {
        var call = await CreateAsync(Ship(stayMinutes: 300));

        Assert.That((await GetAsync($"/api/calls/{call["id"]}/suggestion")).ToJsonString(), Is.EqualTo("""{"slot":null}"""));
    }

    [Test]
    public async Task The_suggestion_respects_planned_ships_and_closures()
    {
        await PlannedAsync(Ship("Other", draught: 2, stayMinutes: 60), "B", "2027-03-01T16:00:00Z");
        var call = await CreateAsync(Ship());
        var before = await GetAsync($"/api/calls/{call["id"]}/suggestion");
        await CloseAsync("2027-03-01T12:00:00Z", "2027-03-02T02:00:00Z");
        var after = await GetAsync($"/api/calls/{call["id"]}/suggestion");

        Assert.Multiple(() =>
        {
            // The other ship leaves berth B at 17:00 and is in the channel until 18:00, so the inbound transit ends just before.
            Assert.That(before["slot"]!.ToJsonString(), Is.EqualTo("""{"berth":"A","arrival":"2027-03-01T17:00:00Z"}"""));
            Assert.That(after["slot"]!.ToJsonString(), Is.EqualTo("""{"berth":"B","arrival":"2027-03-02T05:05:00Z"}"""));
        });
    }

    [Test]
    public async Task Planning_saves_the_slot_and_raises_the_revision()
    {
        var planned = await PlannedAsync(Ship(), "B", "2027-03-01T17:45:00+01:00");

        Assert.Multiple(() =>
        {
            Assert.That((string?)planned["status"], Is.EqualTo("Planned"));
            Assert.That((string?)planned["plannedBerth"], Is.EqualTo("B"));
            Assert.That((string?)planned["plannedArrival"], Is.EqualTo("2027-03-01T16:45:00Z"));
            Assert.That((int?)planned["revision"], Is.EqualTo(2));
        });
        await AssertRecordedChangesAsync(2);
    }

    [Test]
    public async Task A_plan_that_breaks_rules_names_all_of_them_and_changes_nothing()
    {
        var call = await CreateAsync(Ship(length: 100));

        var problem = await AssertProblemAsync(await PlanAsync(call, "B", "2027-03-01T12:45:00Z"), HttpStatusCode.UnprocessableEntity);

        Assert.That(TextsOf(problem["violations"]), Is.EquivalentTo(List("berth.length", "channel.depth", "berth.depth")));
        Assert.That((string?)(await GetAsync(BoardPeriod))["calls"]![0]!["status"], Is.EqualTo("Waiting"));
        await AssertRecordedChangesAsync(1);
    }

    [Test]
    public async Task Checks_run_in_the_order_400_404_409_422()
    {
        var call = await CreateAsync(Ship());
        var unknown = new JsonObject { ["id"] = Guid.NewGuid().ToString(), ["revision"] = 1 };

        await AssertProblemAsync(await PlanAsync(unknown, "X", "2027-03-01T12:45:00Z"), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await PlanAsync(unknown, "B", "2027-03-01T12:45:00Z"), HttpStatusCode.NotFound);
        await AssertProblemAsync(await PlanAsync(call, "B", "2027-03-01T12:45:00Z", revision: 0), HttpStatusCode.Conflict);
        await AssertProblemAsync(await PlanAsync(call, "B", "2027-03-01T12:45:00Z"), HttpStatusCode.UnprocessableEntity);
    }

    [TestCase("0001-01-01T00:00:00Z")]
    [TestCase("9999-12-31T23:59:59Z")]
    public async Task An_arrival_at_the_edge_of_the_calendar_breaks_rules(string arrival)
    {
        var problem = await AssertProblemAsync(await PlanAsync(await CreateAsync(Ship()), "B", arrival), HttpStatusCode.UnprocessableEntity);

        Assert.That(TextsOf(problem["violations"]), Is.EqualTo(List("tide.unknown")));
    }

    [Test]
    public async Task A_cancelled_call_frees_its_place_and_can_not_change_again()
    {
        var planned = await PlannedAsync(Ship("First"), "B", "2027-03-01T16:45:00Z");

        var cancelled = await ReadAsync(await CancelAsync(planned));

        Assert.That(((string?)cancelled["status"], (int?)cancelled["revision"]), Is.EqualTo(("Cancelled", 3)));
        await AssertProblemAsync(await CancelAsync(cancelled), HttpStatusCode.Conflict);
        await AssertProblemAsync(await PlanAsync(cancelled, "B", "2027-03-01T16:45:00Z"), HttpStatusCode.Conflict);
        await PlannedAsync(Ship("Second"), "B", "2027-03-01T16:45:00Z");
    }

    [Test]
    public async Task Cancelling_checks_the_id_and_the_revision()
    {
        var call = await CreateAsync(Ship());

        await AssertProblemAsync(await CancelAsync(call, revision: 2), HttpStatusCode.Conflict);
        await AssertProblemAsync(await CancelAsync(new JsonObject { ["id"] = Guid.NewGuid().ToString() }, revision: 1), HttpStatusCode.NotFound);
        await AssertRecordedChangesAsync(1);
    }

    [Test]
    public async Task History_tells_every_change_newest_first()
    {
        var planned = await PlannedAsync(Ship(), "B", "2027-03-01T16:45:00Z");
        var replanned = await ReadAsync(await PlanAsync(planned, "A", "2027-03-01T16:45:00Z"));
        await CloseAsync("2027-03-01T16:00:00Z", "2027-03-01T17:00:00Z", "Regatta");
        await CancelAsync(replanned, revision: 4);

        var history = (await GetAsync($"/api/calls/{planned["id"]}/history")).AsArray();

        Assert.Multiple(() =>
        {
            Assert.That(
                history.Select(entry => (string?)entry!["kind"]),
                Is.EqualTo(List("Cancelled", "ClosureAffected", "Replanned", "Planned", "Created")));
            Assert.That((string?)history[1]!["details"], Does.Contain("Regatta"));
            Assert.That((string?)history[4]!["at"], Is.EqualTo("2027-02-28T12:00:01Z"));
        });
        await AssertRecordedChangesAsync(5);
    }

    [Test]
    public async Task Unknown_calls_have_no_suggestion_and_no_history()
    {
        await AssertProblemAsync(await Client.GetAsync($"/api/calls/{Guid.NewGuid()}/suggestion"), HttpStatusCode.NotFound);
        await AssertProblemAsync(await Client.GetAsync($"/api/calls/{Guid.NewGuid()}/history"), HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Of_many_ships_that_want_one_place_at_once_one_gets_it()
    {
        var calls = new List<JsonNode>();
        for (var index = 0; index < 8; index++)
        {
            calls.Add(await CreateAsync(Ship($"Ship {index}")));
        }

        // Half of them want the same berth, the others another berth through the same channel.
        var answers = await Task.WhenAll(calls.Select((call, index) => PlanAsync(call, index % 2 == 0 ? "A" : "B", "2027-03-01T16:45:00Z")));

        Assert.That(answers.Select(answer => answer.StatusCode).Order(), Is.EqualTo(
            Enumerable.Repeat(HttpStatusCode.UnprocessableEntity, 7).Prepend(HttpStatusCode.OK)));
        await AssertRecordedChangesAsync(9);
    }

    [Test]
    public async Task Of_two_changes_based_on_one_revision_one_wins()
    {
        var call = await CreateAsync(Ship());

        var answers = await Task.WhenAll(PlanAsync(call, "A", "2027-03-01T16:45:00Z"), PlanAsync(call, "B", "2027-03-01T16:45:00Z"), CancelAsync(call));

        Assert.That(answers.Select(answer => answer.StatusCode).Order(), Is.EqualTo(new[] { HttpStatusCode.OK, HttpStatusCode.Conflict, HttpStatusCode.Conflict }));
    }
}

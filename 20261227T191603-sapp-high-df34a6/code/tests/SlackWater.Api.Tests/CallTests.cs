using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTest
{
    [Test]
    public async Task A_new_call_waits_with_priority_1_and_answers_in_utc()
    {
        var call = await CreateCallAsync(("requestedArrival", "2027-03-01T12:00:00+02:00"));

        var expected = new JsonObject
        {
            ["id"] = call.Text("id"),
            ["vesselName"] = "Aurora",
            ["length"] = 80,
            ["draught"] = 6.4,
            ["needsShorePower"] = false,
            ["requestedArrival"] = "2027-03-01T10:00:00Z",
            ["stayMinutes"] = 180,
            ["priority"] = 1,
            ["status"] = "Waiting",
            ["plannedBerth"] = null,
            ["plannedArrival"] = null,
            ["revision"] = 1,
        };
        Assert.That(call.ToJsonString(), Is.EqualTo(expected.ToJsonString()));
        Assert.That(Guid.TryParse(call.Text("id"), out _));
    }

    [Test]
    public async Task A_time_without_an_offset_is_utc() =>
        Assert.That(
            (await CreateCallAsync(("requestedArrival", "2027-03-01T10:00:00"))).Text("requestedArrival"),
            Is.EqualTo("2027-03-01T10:00:00Z"));

    [TestCase("vesselName", "\"\"")]
    [TestCase("vesselName", "null")]
    [TestCase("vesselName", "\"nul \\u0000 character\"")]
    [TestCase("vesselName", "\"half a \\ud800 character\"")]
    [TestCase("length", "0")]
    [TestCase("length", "\"80\"")]
    [TestCase("length", "1e400")]
    [TestCase("draught", "-1")]
    [TestCase("stayMinutes", "29")]
    [TestCase("stayMinutes", "20161")]
    [TestCase("stayMinutes", "60.5")]
    [TestCase("priority", "0")]
    [TestCase("priority", "6")]
    [TestCase("requestedArrival", "\"tomorrow\"")]
    public async Task Invalid_input_is_refused_and_saves_nothing(string field, string value)
    {
        var body = Ship();
        body.Remove(field);
        var text = body.ToJsonString().Replace("}", $",\"{field}\":{value}}}", StringComparison.Ordinal);

        var response = await Client.PostAsync("/api/calls", new StringContent(text, null, "application/json"));

        await response.ReadProblemAsync(HttpStatusCode.BadRequest);
        Assert.That(await Server.CountAsync("calls"), Is.Zero);
    }

    [TestCase("vesselName")]
    [TestCase("length")]
    [TestCase("requestedArrival")]
    public async Task A_missing_field_is_refused(string field)
    {
        var ship = Ship();
        ship.Remove(field);

        await (await PostAsync("/api/calls", ship)).ReadProblemAsync(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task The_limits_themselves_are_allowed()
    {
        await CreateCallAsync(("vesselName", new string('x', 100)), ("stayMinutes", 30), ("priority", 5));
        await CreateCallAsync(("vesselName", "x"), ("stayMinutes", 20160), ("priority", 1));
        await (await PostAsync("/api/calls", Ship(("vesselName", new string('x', 101)))))
            .ReadProblemAsync(HttpStatusCode.BadRequest);
    }

    [TestCase(180, "2027-03-01T16:45:00Z")]
    [TestCase(300, null)]
    public async Task The_suggestion_follows_the_worked_examples(int stay, string? arrival)
    {
        var call = await CreateCallAsync(("stayMinutes", stay));

        var answer = await GetAsync($"/api/calls/{call.Text("id")}/suggestion");

        var expected = arrival is null ? null : new JsonObject { ["berth"] = "B", ["arrival"] = arrival };
        Assert.That(JsonNode.DeepEquals(answer["slot"], expected), answer.ToJsonString());
    }

    [Test]
    public async Task The_suggestion_avoids_other_ships_but_not_the_own_plan()
    {
        var first = await PlanAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");
        var second = await CreateCallAsync();

        var own = await GetAsync($"/api/calls/{first.Text("id")}/suggestion");
        var other = await GetAsync($"/api/calls/{second.Text("id")}/suggestion");

        Assert.Multiple(() =>
        {
            Assert.That(own["slot"]!.AsObject().Text("arrival"), Is.EqualTo("2027-03-01T16:45:00Z"));
            Assert.That(other["slot"]!.AsObject().Text("arrival"), Is.EqualTo("2027-03-01T17:45:00Z"));
            Assert.That(other["slot"]!.AsObject().Text("berth"), Is.EqualTo("A"));
        });
    }

    [Test]
    public async Task Planning_and_planning_again_raise_the_revision_and_write_history_and_outbox()
    {
        var call = await CreateCallAsync();

        var planned = await PlanAsync(call, "B", "2027-03-01T18:45:00+02:00");
        var replanned = await PlanAsync(planned, "A", "2027-03-01T17:00:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(planned.Text("status"), Is.EqualTo("Planned"));
            Assert.That(planned.Text("plannedArrival"), Is.EqualTo("2027-03-01T16:45:00Z"));
            Assert.That(planned.Number("revision"), Is.EqualTo(2));
            Assert.That(replanned.Text("plannedBerth"), Is.EqualTo("A"));
            Assert.That(replanned.Number("revision"), Is.EqualTo(3));
        });
        Assert.That(await HistoryOfAsync(call), Is.EqualTo(["Replanned", "Planned", "Created"]));
        Assert.That(await Server.CountAsync("outbox_messages"), Is.EqualTo(3));
    }

    [Test]
    public async Task A_plan_that_breaks_rules_names_all_of_them_and_changes_nothing()
    {
        var call = await CreateCallAsync(("length", 100), ("needsShorePower", true));

        var problem = await (await TryPlanAsync(call, "B", "2027-03-01T12:00:00Z"))
            .ReadProblemAsync(HttpStatusCode.UnprocessableEntity);

        Assert.That(
            problem.Texts("violations"),
            Is.EquivalentTo(["berth.length", "berth.power", "channel.depth", "berth.depth"]));
        Assert.That((await FindOnBoardAsync(call)).ToJsonString(), Is.EqualTo(call.ToJsonString()));
        Assert.That(await HistoryOfAsync(call), Is.EqualTo(["Created"]));
        Assert.That(await Server.CountAsync("outbox_messages"), Is.EqualTo(1));
    }

    [Test]
    public async Task Checks_run_in_the_order_input_id_revision_rules()
    {
        var call = await CreateCallAsync();
        var unknown = new JsonObject { ["id"] = Guid.NewGuid().ToString(), ["revision"] = 1 };
        var stale = new JsonObject { ["id"] = call.Text("id"), ["revision"] = 7 };

        await (await TryPlanAsync(unknown, "Z", "2027-03-01T12:00:00Z")).ReadProblemAsync(HttpStatusCode.BadRequest);
        await (await TryPlanAsync(unknown, "B", "2027-03-01T12:00:00Z")).ReadProblemAsync(HttpStatusCode.NotFound);
        await (await TryPlanAsync(stale, "B", "2027-03-01T12:00:00Z")).ReadProblemAsync(HttpStatusCode.Conflict);
        await (await TryPlanAsync(call, "B", "2027-03-01T12:00:00Z")).ReadProblemAsync(HttpStatusCode.UnprocessableEntity);
    }

    [Test]
    public async Task A_cancelled_call_leaves_the_board_frees_its_berth_and_cannot_change_again()
    {
        var call = await PlanAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");

        var cancelled = await (await TryCancelAsync(call)).ReadAsync(HttpStatusCode.OK);

        Assert.That(cancelled.Text("status"), Is.EqualTo("Cancelled"));
        Assert.That(cancelled.Number("revision"), Is.EqualTo(3));
        await (await TryCancelAsync(cancelled)).ReadProblemAsync(HttpStatusCode.Conflict);
        await (await TryPlanAsync(cancelled, "B", "2027-03-01T16:45:00Z")).ReadProblemAsync(HttpStatusCode.Conflict);
        Assert.That((await GetBoardAsync()).Items("calls"), Is.Empty);
        Assert.That(await HistoryOfAsync(call), Is.EqualTo(["Cancelled", "Planned", "Created"]));
        await PlanAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");
    }

    [Test]
    public async Task Cancelling_needs_the_latest_revision_and_a_known_call()
    {
        var call = await CreateCallAsync();
        await PlanAsync(call, "B", "2027-03-01T16:45:00Z");

        await (await TryCancelAsync(call)).ReadProblemAsync(HttpStatusCode.Conflict);
        await (await TryCancelAsync(new JsonObject { ["id"] = Guid.NewGuid().ToString(), ["revision"] = 1 }))
            .ReadProblemAsync(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Only_one_of_many_competing_plans_succeeds()
    {
        var calls = new List<JsonObject>();
        for (var i = 0; i < 6; i++)
        {
            calls.Add(await CreateCallAsync());
        }

        var answers = await Task.WhenAll(calls.Select(call => TryPlanAsync(call, "B", "2027-03-01T16:45:00Z")));

        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(5));
    }

    [Test]
    public async Task Only_one_of_many_changes_from_the_same_revision_succeeds()
    {
        var call = await CreateCallAsync();

        var answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => TryPlanAsync(call, "B", "2027-03-01T16:45:00Z")));

        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.Conflict), Is.EqualTo(5));
    }

    [Test]
    public async Task Unknown_calls_have_no_suggestion_and_no_history()
    {
        await (await Client.GetAsync($"/api/calls/{Guid.NewGuid()}/suggestion")).ReadProblemAsync(HttpStatusCode.NotFound);
        await (await Client.GetAsync($"/api/calls/{Guid.NewGuid()}/history")).ReadProblemAsync(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task History_tells_when_and_what()
    {
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);
        var call = await PlanAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");

        var events = await Client.GetFromJsonAsync<JsonArray>($"/api/calls/{call.Text("id")}/history");

        var latest = events![0]!.AsObject();
        Assert.Multiple(() =>
        {
            Assert.That(latest.Text("details"), Is.EqualTo("Berth B, 2027-03-01 16:45"));
            Assert.That(latest.Text("at"), Does.EndWith("Z"));
            Assert.That(latest["at"]!.GetValue<DateTimeOffset>(), Is.InRange(before, DateTimeOffset.UtcNow.AddSeconds(1)));
        });
    }
}

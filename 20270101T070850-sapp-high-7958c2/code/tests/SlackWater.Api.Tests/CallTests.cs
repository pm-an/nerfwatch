using System.Net;
using System.Text;
using System.Text.Json;

namespace SlackWater.Api.Tests;

public class CallTests : ApiTest
{
    [Test]
    public async Task Created_call_waits_with_revision_1_and_utc_times()
    {
        var call = await SendAsync(HttpMethod.Post, "/api/calls", NewCall(requestedArrival: "2027-03-01T12:30:00+02:00", draught: 6.4m), HttpStatusCode.Created);

        Assert.Multiple(() =>
        {
            Assert.That(call.GetProperty("requestedArrival").GetString(), Is.EqualTo("2027-03-01T10:30:00Z"));
            Assert.That(call.GetProperty("status").GetString(), Is.EqualTo("Waiting"));
            Assert.That(call.GetProperty("revision").GetInt32(), Is.EqualTo(1));
            Assert.That(call.GetProperty("draught").GetDecimal(), Is.EqualTo(6.4m));
            Assert.That(call.GetProperty("plannedBerth").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(call.GetProperty("plannedArrival").ValueKind, Is.EqualTo(JsonValueKind.Null));
        });
    }

    [Test]
    public async Task Priority_is_1_unless_given()
    {
        var call = await SendAsync(
            HttpMethod.Post,
            "/api/calls",
            new { vesselName = "Aurora", length = 80, draught = 2, needsShorePower = false, requestedArrival = "2027-03-01T08:00:00", stayMinutes = 60 },
            HttpStatusCode.Created);

        Assert.That(call.GetProperty("priority").GetInt32(), Is.EqualTo(1));
        Assert.That(call.GetProperty("requestedArrival").GetString(), Is.EqualTo("2027-03-01T08:00:00Z"), "a time without offset is UTC");
    }

    [TestCase("vesselName", "\"\"")]
    [TestCase("vesselName", "null")]
    [TestCase("vesselName", "\"a\\u0000b\"")]
    [TestCase("vesselName", "\"\\ud800\"")]
    [TestCase("length", "0")]
    [TestCase("length", "\"80\"")]
    [TestCase("length", "1e400")]
    [TestCase("draught", "-1")]
    [TestCase("needsShorePower", "1")]
    [TestCase("stayMinutes", "29")]
    [TestCase("stayMinutes", "20161")]
    [TestCase("stayMinutes", "60.5")]
    [TestCase("priority", "0")]
    [TestCase("priority", "6")]
    [TestCase("priority", "null")]
    [TestCase("requestedArrival", "\"1 March\"")]
    [TestCase("requestedArrival", "\"2027-02-30T08:00:00Z\"")]
    [TestCase("requestedArrival", "\"0001-01-01T00:00:00+14:00\"")]
    [TestCase("requestedArrival", "5")]
    public async Task Invalid_field_is_a_400_and_saves_nothing(string field, string json)
    {
        var fields = JsonSerializer.SerializeToNode(NewCall())!.AsObject();
        fields.Remove(field);
        var body = fields.ToJsonString().TrimEnd('}') + $",\"{field}\":{json}}}";
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        using var response = await Client.PostAsync("/api/calls", content);

        await ReadAsync(response, HttpStatusCode.BadRequest);
        Assert.That(await CountAsync("ship_calls"), Is.Zero);
    }

    [Test]
    public async Task Vessel_name_may_have_100_characters()
    {
        await CreateAsync(NewCall(vesselName: new string('é', 100)));
        await SendAsync(HttpMethod.Post, "/api/calls", NewCall(vesselName: new string('é', 101)), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Suggestion_matches_the_worked_examples()
    {
        var fits = await CreateAsync(NewCall(draught: 6.4m, requestedArrival: "2027-03-01T10:00:00Z", stayMinutes: 180));
        var tooLong = await CreateAsync(NewCall(draught: 6.4m, requestedArrival: "2027-03-01T10:00:00Z", stayMinutes: 300));

        var slot = (await GetAsync($"/api/calls/{fits}/suggestion")).GetProperty("slot");
        var none = (await GetAsync($"/api/calls/{tooLong}/suggestion")).GetProperty("slot");

        Assert.Multiple(() =>
        {
            Assert.That(slot.GetProperty("berth").GetString(), Is.EqualTo("B"));
            Assert.That(slot.GetProperty("arrival").GetString(), Is.EqualTo("2027-03-01T16:45:00Z"));
            Assert.That(none.ValueKind, Is.EqualTo(JsonValueKind.Null));
        });
    }

    [Test]
    public async Task Planning_saves_the_berth_and_arrival()
    {
        var id = await CreateAsync(NewCall());

        var call = await PlanAsync(id, "A", "2027-03-01T09:00:00+01:00");

        Assert.Multiple(() =>
        {
            Assert.That(call.GetProperty("status").GetString(), Is.EqualTo("Planned"));
            Assert.That(call.GetProperty("plannedBerth").GetString(), Is.EqualTo("A"));
            Assert.That(call.GetProperty("plannedArrival").GetString(), Is.EqualTo("2027-03-01T08:00:00Z"));
            Assert.That(call.GetProperty("revision").GetInt32(), Is.EqualTo(2));
        });
        Assert.That((await FindOnBoardAsync(id)).GetRawText(), Is.EqualTo(call.GetRawText()));
    }

    [Test]
    public async Task Plan_that_breaks_rules_is_a_422_with_every_code_and_changes_nothing()
    {
        var other = await CreateAsync(NewCall());
        await PlanAsync(other, "B", "2027-03-01T08:00:00Z");
        var id = await CreateAsync(NewCall(length: 100, needsShorePower: true));

        var problem = await PlanAsync(id, "B", "2027-03-01T08:30:00Z", expected: HttpStatusCode.UnprocessableEntity);

        AssertViolations(problem, "berth.length", "berth.power", "berth.occupied", "channel.busy");
        Assert.That((await FindOnBoardAsync(id)).GetProperty("revision").GetInt32(), Is.EqualTo(1));
    }

    [Test]
    public async Task Plan_is_checked_for_400_then_404_then_409_then_422()
    {
        var id = await CreateAsync(NewCall());

        await PlanAsync(Guid.NewGuid(), "X", "2027-03-01T08:00:00Z", expected: HttpStatusCode.BadRequest);
        await PlanAsync(id, "\0", "2027-03-01T08:00:00Z", revision: 7, HttpStatusCode.BadRequest);
        await PlanAsync(Guid.NewGuid(), "A", "2027-03-01T08:00:00Z", revision: 7, HttpStatusCode.NotFound);
        await PlanAsync(id, "A", "2030-01-01T00:00:00Z", revision: 7, HttpStatusCode.Conflict);
        await PlanAsync(id, "A", "9999-12-31T23:59:59Z", expected: HttpStatusCode.UnprocessableEntity);
        await PlanAsync(id, "A", "0001-01-01T00:00:00Z", expected: HttpStatusCode.UnprocessableEntity);
        Assert.That(await CountAsync("call_events"), Is.EqualTo(1));
    }

    [Test]
    public async Task Cancelled_call_cannot_be_changed_and_leaves_the_board()
    {
        var id = await CreateAsync(NewCall());

        await CancelAsync(id, 2, HttpStatusCode.Conflict);
        var cancelled = await CancelAsync(id, 1, HttpStatusCode.OK);

        Assert.That(cancelled.GetProperty("status").GetString(), Is.EqualTo("Cancelled"));
        await CancelAsync(id, 2, HttpStatusCode.Conflict);
        await PlanAsync(id, "A", "2027-03-01T08:00:00Z", revision: 2, HttpStatusCode.Conflict);
        await CancelAsync(Guid.NewGuid(), 1, HttpStatusCode.NotFound);
        var board = await GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z");
        Assert.That(board.GetProperty("calls").GetArrayLength(), Is.Zero);
    }

    [Test]
    public async Task Requests_that_compete_for_the_channel_never_both_succeed()
    {
        var ids = new List<Guid>();
        for (var i = 0; i < 6; i++)
        {
            ids.Add(await CreateAsync(NewCall()));
        }

        var answers = await Task.WhenAll(ids.Select((id, i) => Client.PutAsync(
            new Uri($"/api/calls/{id}/plan", UriKind.Relative),
            new StringContent($$"""{"berth":"{{"ABC"[i % 3]}}","arrival":"2027-03-01T08:00:00Z","expectedRevision":1}""", Encoding.UTF8, "application/json"))));

        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(5));
    }

    [Test]
    public async Task History_has_every_change_newest_first_with_one_outbox_message_each()
    {
        var id = await CreateAsync(NewCall());
        await PlanAsync(id, "A", "2027-03-01T08:00:00Z");
        await PlanAsync(id, "C", "2027-03-01T08:30:00Z", revision: 2);
        await AddClosureAsync("2027-03-01T08:00:00Z", "2027-03-01T08:10:00Z");
        await PlanAsync(id, "A", "2027-03-01T09:15:00Z", revision: 4);
        await CancelAsync(id, 5, HttpStatusCode.OK);

        var history = await GetAsync($"/api/calls/{id}/history");

        Assert.That(
            string.Join(' ', history.EnumerateArray().Select(change => change.GetProperty("kind").GetString())),
            Is.EqualTo("Cancelled Replanned ClosureAffected Replanned Planned Created"));
        Assert.That(history[1].GetProperty("details").GetString(), Does.Contain("Berth A, 2027-03-01 09:15 UTC").And.Contain("berth C"));
        Assert.That(history[0].GetProperty("at").GetString(), Does.EndWith("Z"));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(6));
    }

    private Task<JsonElement> CancelAsync(Guid id, int revision, HttpStatusCode expected) =>
        SendAsync(HttpMethod.Post, $"/api/calls/{id}/cancel", new { expectedRevision = revision }, expected);
}

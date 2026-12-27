using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Api.Tests;

public class CallTests : ApiTest
{
    private static readonly string[] SeededBerths = ["A", "B", "C"];

    private const string Period = "/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z";

    [Test]
    public async Task The_empty_database_is_seeded()
    {
        var board = await Client.GetFromJsonAsync<BoardResponse>(Period, Json);

        Assert.Multiple(() =>
        {
            Assert.That(board!.Berths.Select(berth => berth.Code), Is.EqualTo(SeededBerths));
            Assert.That(board.Rules.Single().TransitMinutes, Is.EqualTo(60));
            Assert.That(board.Tides, Has.Count.EqualTo(9), "the points in the period and one after it");
            Assert.That(board.Calls, Is.Empty);
        });
    }

    [Test]
    public async Task A_new_call_waits_with_priority_one_and_answers_in_utc()
    {
        var response = await PostJsonAsync("/api/calls", """
            {"vesselName":"Tern","length":80,"draught":6.4,"needsShorePower":false,
             "requestedArrival":"2027-03-01T12:00:00+02:00","stayMinutes":180}
            """);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(body, Does.Contain("\"requestedArrival\":\"2027-03-01T10:00:00Z\""));
            Assert.That(body, Does.Contain("\"priority\":1").And.Contain("\"status\":\"Waiting\""));
            Assert.That(body, Does.Contain("\"plannedBerth\":null").And.Contain("\"revision\":1"));
        });
    }

    [TestCase("""{"vesselName":""}""")]
    [TestCase("""{"vesselName":"ab\u0000"}""")]
    [TestCase("""{"vesselName":"\ud800"}""")]
    [TestCase("""{"vesselName":null}""")]
    [TestCase("""{"length":0}""")]
    [TestCase("""{"length":1e400}""")]
    [TestCase("""{"draught":-1}""")]
    [TestCase("""{"stayMinutes":29}""")]
    [TestCase("""{"stayMinutes":20161}""")]
    [TestCase("""{"priority":6}""")]
    [TestCase("""{"requestedArrival":"tomorrow"}""")]
    [TestCase("""{"requestedArrival":"0001-01-01T00:00:00+05:00"}""")]
    [TestCase("""{"needsShorePower":null}""")]
    public async Task Invalid_input_is_refused(string change)
    {
        var call = JsonSerializer.SerializeToNode(NewCall())!.AsObject();
        call.Remove(change.Split('"')[1]);
        var body = $"{call.ToJsonString()[..^1]},{change[1..]}";

        await ProblemAsync(await PostJsonAsync("/api/calls", body), HttpStatusCode.BadRequest);
        Assert.That(await QueryAsync(db => db.Calls.CountAsync()), Is.Zero);
    }

    [TestCase("""{"vesselName":"Tern"}""")]
    [TestCase("not json")]
    [TestCase("null")]
    [TestCase("")]
    public async Task A_missing_field_or_a_body_that_is_not_json_is_refused(string body) =>
        await ProblemAsync(await PostJsonAsync("/api/calls", body), HttpStatusCode.BadRequest);

    [TestCase("GET", "/api/nothing", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/not-an-id/history", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/calls", HttpStatusCode.MethodNotAllowed)]
    [TestCase("POST", "/api/calls", HttpStatusCode.UnsupportedMediaType)]
    [TestCase("GET", "/api/board", HttpStatusCode.BadRequest)]
    [TestCase("GET", "/api/board?from=2027-03-02T00:00:00Z&to=2027-03-02T00:00:00Z", HttpStatusCode.BadRequest)]
    [TestCase("GET", "/api/board?from=2027-03-01T00:00:00Z&to=2027-04-02T00:00:00Z", HttpStatusCode.BadRequest)]
    public async Task Every_failure_is_a_problem_document(string method, string url, HttpStatusCode status)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        request.Headers.Add("Accept", "text/html");

        await ProblemAsync(await Client.SendAsync(request), status);
    }

    [Test]
    public async Task The_suggestion_is_the_first_slot_the_water_allows()
    {
        var call = await CreateCallAsync();

        var suggestion = await Client.GetFromJsonAsync<SuggestionResponse>($"/api/calls/{call.Id}/suggestion", Json);

        Assert.That(suggestion!.Slot, Is.EqualTo(new SlotResponse("B", DateTimeOffset.Parse("2027-03-01T16:45Z", null))));
    }

    [Test]
    public async Task A_call_without_a_slot_has_a_null_suggestion()
    {
        var call = await CreateCallAsync(NewCall(stayMinutes: 300));

        var body = await Client.GetStringAsync($"/api/calls/{call.Id}/suggestion");

        Assert.That(body, Is.EqualTo("""{"slot":null}"""));
    }

    [Test]
    public async Task Planning_saves_the_stay_with_its_history_and_outbox()
    {
        var call = await CreateCallAsync();

        var planned = await PlannedAsync(call, "B", "2027-03-01T16:45:00Z");

        var history = await Client.GetFromJsonAsync<List<EventResponse>>($"/api/calls/{call.Id}/history", Json);
        Assert.Multiple(async () =>
        {
            Assert.That((planned.Status, planned.PlannedBerth, planned.Revision), Is.EqualTo((CallStatus.Planned, "B", 2)));
            Assert.That(history!.Select(entry => entry.Kind), Is.EqualTo(new[] { CallEventKind.Planned, CallEventKind.Created }));
            Assert.That(await QueryAsync(db => db.Outbox.CountAsync()), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task A_plan_that_breaks_rules_names_them_and_changes_nothing()
    {
        var call = await CreateCallAsync();

        var problem = await ProblemAsync(
            await PlanAsync(call, "B", "2027-03-01T12:45:00Z"), HttpStatusCode.UnprocessableEntity);

        Assert.Multiple(async () =>
        {
            Assert.That(Violations(problem), Is.EquivalentTo(new[] { ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth }));
            Assert.That(await QueryAsync(db => db.Events.CountAsync()), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Checks_go_from_input_to_existence_to_revision_to_rules()
    {
        var call = await CreateCallAsync();
        var unknown = call with { Id = Guid.NewGuid() };
        var stale = call with { Revision = 7 };

        await ProblemAsync(await PlanAsync(unknown, "Z\0", "2027-03-01T12:45:00Z"), HttpStatusCode.BadRequest);
        await ProblemAsync(await PlanAsync(unknown, "B", "2027-03-01T12:45:00Z"), HttpStatusCode.NotFound);
        await ProblemAsync(await PlanAsync(stale, "B", "2027-03-01T12:45:00Z"), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task A_cancelled_call_cannot_be_planned_or_cancelled_again()
    {
        var call = await CreateCallAsync();
        var cancelled = await ReadAsync<CallResponse>(await CancelAsync(call));

        await ProblemAsync(await CancelAsync(cancelled), HttpStatusCode.Conflict);
        await ProblemAsync(await PlanAsync(cancelled, "B", "2027-03-01T16:45:00Z"), HttpStatusCode.Conflict);
        var board = await Client.GetFromJsonAsync<BoardResponse>(Period, Json);
        Assert.That(board!.Calls, Is.Empty);
    }

    [Test]
    public async Task Two_requests_for_the_same_water_never_both_succeed()
    {
        var calls = new List<CallResponse>();
        for (var index = 0; index < 6; index++)
        {
            calls.Add(await CreateCallAsync(NewCall($"Ship {index}")));
        }

        var responses = await Task.WhenAll(calls.Select(call => PlanAsync(call, "B", "2027-03-01T16:45:00Z")));

        Assert.That(responses.Count(response => response.IsSuccessStatusCode), Is.EqualTo(1));
        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(5));
    }

    [TestCase("2027-03-01T15:00:00Z", "2027-03-01T15:45:00Z", false)]
    [TestCase("2027-03-01T15:00:00Z", "2027-03-01T15:46:00Z", true)]
    [TestCase("2027-03-01T20:45:00Z", "2027-03-02T00:00:00Z", false)]
    [TestCase("2027-03-01T20:44:00Z", "2027-03-02T00:00:00Z", true)]
    public async Task The_board_shows_planned_calls_whose_visit_touches_the_period(string from, string to, bool shown)
    {
        // 16:45 for three hours, so the visit with both transits runs from 15:45 to 20:45.
        await PlannedAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");

        var board = await Client.GetFromJsonAsync<BoardResponse>($"/api/board?from={from}&to={to}", Json);

        Assert.That(board!.Calls, Has.Count.EqualTo(shown ? 1 : 0));
    }

    [Test]
    public async Task Unusual_but_valid_calls_do_not_stop_the_others()
    {
        await CreateCallAsync(NewCall("First", "0001-01-01T00:00:00Z", 20160));
        await CreateCallAsync(NewCall("Last", "9999-12-31T23:59:59.9999999Z", 20160));
        await CreateCallAsync(NewCall("Deep", length: decimal.MaxValue, draught: decimal.MaxValue));
        var normal = await CreateCallAsync();

        var board = await Client.GetAsync(Period);
        var dayPlan = await Client.GetAsync("/api/day-plan");

        Assert.That(board.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(dayPlan.StatusCode, Is.EqualTo(HttpStatusCode.OK), await dayPlan.Content.ReadAsStringAsync());
        Assert.That(await dayPlan.Content.ReadAsStringAsync(), Does.Contain(normal.Id.ToString()));
        foreach (var call in (await board.Content.ReadFromJsonAsync<BoardResponse>(Json))!.Calls)
        {
            var suggestion = await Client.GetAsync($"/api/calls/{call.Id}/suggestion");
            Assert.That(suggestion.StatusCode, Is.EqualTo(HttpStatusCode.OK), call.VesselName);
            await ProblemAsync(
                await PlanAsync(call, "B", "9999-12-31T23:59:59Z"), HttpStatusCode.UnprocessableEntity);
        }
    }

    [Test]
    public async Task Health_answers_when_the_database_does() =>
        Assert.That((await Client.GetAsync("/health")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

    private Task<HttpResponseMessage> CancelAsync(CallResponse call) =>
        Client.PostAsJsonAsync($"/api/calls/{call.Id}/cancel", new { expectedRevision = call.Revision });
}

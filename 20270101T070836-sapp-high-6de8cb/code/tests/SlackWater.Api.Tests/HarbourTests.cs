using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class HarbourTests : ApiFixture
{
    private static readonly string[] SeedBerths = ["A", "B", "C"];
    private static readonly string[] LeavingAndWaiting = ["Leaving", "Waiting"];
    private static readonly string[] OnlyWaiting = ["Waiting"];
    private static readonly string[] OnlyCaught = ["Caught"];
    private static readonly string[] OccupiedAndBusy = ["berth.occupied", "channel.busy"];

    private const string Period = "/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z";

    [Test]
    public async Task An_empty_database_gets_the_seed_harbour()
    {
        var board = await GetAsync(Period);

        Assert.Multiple(() =>
        {
            Assert.That(
                board.GetProperty("berths").EnumerateArray().Select(berth => Text(berth, "code")),
                Is.EqualTo(SeedBerths));
            Assert.That(board.GetProperty("rules")[0].GetProperty("transitMinutes").GetInt32(), Is.EqualTo(60));
            var tides = board.GetProperty("tides").EnumerateArray().Select(tide => Text(tide, "at")).ToList();
            Assert.That(tides[^1], Is.EqualTo("2027-03-03T01:50:00Z"), "the nearest point after the period");
        });
    }

    [Test]
    public async Task The_board_shows_open_calls_and_the_visits_that_reach_into_the_period()
    {
        await CreateAsync(NewCall("Waiting", requested: "2027-06-01T00:00:00Z"));
        var leaving = await CreateAsync(NewCall("Leaving", draught: 3));
        var gone = await CreateAsync(NewCall("Cancelled"));
        await ReadAsync(await PlanAsync(leaving, "A", "2027-03-01T10:00:00Z"), HttpStatusCode.OK);
        await Client.PostAsJsonAsync($"/api/calls/{Id(gone)}/cancel", new { expectedRevision = 1 });

        var wayOut = await GetAsync("/api/board?from=2027-03-01T13:30:00Z&to=2027-03-02T00:00:00Z");
        var later = await GetAsync("/api/board?from=2027-03-01T14:00:00Z&to=2027-03-02T00:00:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(Names(wayOut), Is.EquivalentTo(LeavingAndWaiting));
            Assert.That(Names(later), Is.EqualTo(OnlyWaiting));
        });
    }

    [TestCase("")]
    [TestCase("?from=2027-03-02T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-02T00:00:00Z")]
    public async Task A_period_must_be_given_in_order_and_within_31_days(string query) =>
        await ProblemAsync(
            await Client.GetAsync(new Uri($"/api/board{query}", UriKind.Relative)), HttpStatusCode.BadRequest);

    [Test]
    public async Task A_closure_sends_the_calls_in_its_way_back_and_frees_their_berth()
    {
        var caught = await CreateAsync(NewCall("Caught", draught: 3));
        var staying = await CreateAsync(NewCall("Staying", draught: 3));
        await ReadAsync(await PlanAsync(caught, "A", "2027-03-01T10:00:00Z"), HttpStatusCode.OK);
        await ReadAsync(await PlanAsync(staying, "C", "2027-03-01T07:00:00Z"), HttpStatusCode.OK);

        var answer = await ReadAsync(
            await Client.PostAsJsonAsync(
                "/api/closures", new { from = "2027-03-01T09:00:00Z", to = "2027-03-01T09:30:00Z", reason = "Fog" }),
            HttpStatusCode.Created);

        var affected = answer.GetProperty("affectedCalls").EnumerateArray().ToList();
        var next = await CreateAsync(NewCall("Next", draught: 3));
        Assert.Multiple(async () =>
        {
            Assert.That(affected.Select(call => Text(call, "vesselName")), Is.EqualTo(OnlyCaught));
            Assert.That(Text(affected[0], "status"), Is.EqualTo("NeedsReplan"));
            Assert.That(Text(affected[0], "plannedBerth"), Is.EqualTo("A"));
            Assert.That(await CountAsync("call_events"), Is.EqualTo(6));
            Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(6));
            await ReadAsync(await PlanAsync(next, "A", "2027-03-01T12:00:00Z"), HttpStatusCode.OK);
        });
    }

    [Test]
    public async Task A_day_plan_is_proposed_without_saving_and_saved_as_a_whole()
    {
        await CreateAsync(NewCall("First", priority: 2));
        await CreateAsync(NewCall("Second", priority: 5));
        var deep = await CreateAsync(NewCall("Too deep", draught: 20));

        var proposal = await GetAsync("/api/day-plan");
        var eventsAfterProposal = await CountAsync("call_events");
        var saved = await ReadAsync(
            await Client.PutAsJsonAsync("/api/day-plan", new { stays = proposal.GetProperty("stays") }),
            HttpStatusCode.OK);

        Assert.Multiple(() =>
        {
            Assert.That(eventsAfterProposal, Is.EqualTo(3));
            Assert.That(proposal.GetProperty("leftOut")[0].GetString(), Is.EqualTo(Id(deep)));
            Assert.That(proposal.GetProperty("cost").GetInt32(), Is.GreaterThan(4320));
            Assert.That(
                saved.GetProperty("calls").EnumerateArray().Select(Id),
                Is.EqualTo(proposal.GetProperty("stays").EnumerateArray().Select(stay => Text(stay, "callId"))));
        });
    }

    [Test]
    public async Task One_broken_stay_saves_none_and_lists_every_code_once()
    {
        var first = await CreateAsync(NewCall(draught: 3));
        var second = await CreateAsync(NewCall(draught: 3));

        var problem = await ProblemAsync(
            await SaveAsync(Stay(first, "A", "2027-03-01T10:00:00Z"), Stay(second, "A", "2027-03-01T10:00:00Z")),
            HttpStatusCode.UnprocessableEntity);

        Assert.Multiple(async () =>
        {
            Assert.That(
                problem.GetProperty("violations").EnumerateArray().Select(code => code.GetString()),
                Is.EquivalentTo(OccupiedAndBusy));
            Assert.That(await CountAsync("call_events"), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task Two_planned_calls_can_swap_places_in_one_request()
    {
        var first = await CreateAsync(NewCall(draught: 3));
        var second = await CreateAsync(NewCall(draught: 3));
        await ReadAsync(await PlanAsync(first, "A", "2027-03-01T10:00:00Z"), HttpStatusCode.OK);
        await ReadAsync(await PlanAsync(second, "C", "2027-03-01T15:00:00Z"), HttpStatusCode.OK);

        await ReadAsync(
            await SaveAsync(
                Stay(first, "C", "2027-03-01T15:00:00Z", 2), Stay(second, "A", "2027-03-01T10:00:00Z", 2)),
            HttpStatusCode.OK);
    }

    [Test]
    public async Task A_day_plan_is_checked_for_input_then_ids_then_revisions()
    {
        var call = await CreateAsync(NewCall(draught: 3));
        var stay = Stay(call, "A", "2027-03-01T10:00:00Z");
        var unknown = new { callId = Guid.NewGuid(), berth = "A", arrival = "2027-03-01T10:00:00Z", expectedRevision = 1 };
        var stale = Stay(call, "A", "2027-03-01T10:00:00Z", 7);

        await ProblemAsync(await SaveAsync(), HttpStatusCode.BadRequest);
        await ProblemAsync(await SaveAsync(stay, stay), HttpStatusCode.BadRequest);
        await ProblemAsync(await SaveAsync([null!]), HttpStatusCode.BadRequest);
        await ProblemAsync(await SaveAsync(stale, unknown), HttpStatusCode.NotFound);
        await ProblemAsync(await SaveAsync(stale), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Extreme_calls_and_closures_leave_the_others_served()
    {
        var usual = await CreateAsync(NewCall("Usual"));
        await CreateAsync(NewCall("Huge", length: decimal.MaxValue, draught: decimal.MaxValue, stayMinutes: 20160));
        await CreateAsync(NewCall("Ancient", requested: "1000-01-01T00:00:00Z"));
        var far = await CreateAsync(NewCall("Far", requested: "9000-01-01T00:00:00Z", stayMinutes: 20160));
        await ReadAsync(
            await Client.PostAsJsonAsync(
                "/api/closures",
                new { from = "1000-01-01T00:00:00Z", to = "1001-01-01T00:00:00Z", reason = "Long ago" }),
            HttpStatusCode.Created);

        var board = await GetAsync(Period);
        var suggestion = await GetAsync($"/api/calls/{Id(usual)}/suggestion");
        var farSuggestion = await GetAsync($"/api/calls/{Id(far)}/suggestion");
        await GetAsync("/api/board?from=9000-01-01T00:00:00Z&to=9000-01-03T00:00:00Z");
        var proposal = await GetAsync("/api/day-plan");

        Assert.Multiple(() =>
        {
            Assert.That(Names(board), Has.Length.EqualTo(4));
            Assert.That(suggestion.GetProperty("slot").ValueKind, Is.EqualTo(JsonValueKind.Object));
            Assert.That(farSuggestion.GetProperty("slot").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(proposal.GetProperty("stays").GetArrayLength(), Is.EqualTo(1));
            Assert.That(proposal.GetProperty("leftOut").GetArrayLength(), Is.EqualTo(3));
        });
    }

    [TestCase("GET", "/api/unknown", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/calls", HttpStatusCode.MethodNotAllowed)]
    [TestCase("GET", "/api/calls/not-a-guid/suggestion", HttpStatusCode.NotFound)]
    public async Task Errors_outside_the_controllers_are_problems_too(
        string method, string url, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        request.Headers.Accept.ParseAdd("text/html");

        await ProblemAsync(await Client.SendAsync(request), expected);
    }

    [Test]
    public async Task Health_answers_while_the_database_does() =>
        Assert.That(
            (await Client.GetAsync(new Uri("/health", UriKind.Relative))).StatusCode, Is.EqualTo(HttpStatusCode.OK));

    private static object Stay(JsonElement call, string berth, string arrival, int revision = 1) =>
        new { callId = Id(call), berth, arrival, expectedRevision = revision };

    private static string[] Names(JsonElement board) =>
        [.. board.GetProperty("calls").EnumerateArray().Select(call => Text(call, "vesselName"))];

    private Task<HttpResponseMessage> SaveAsync(params object[] stays) =>
        Client.PutAsJsonAsync("/api/day-plan", new { stays });
}

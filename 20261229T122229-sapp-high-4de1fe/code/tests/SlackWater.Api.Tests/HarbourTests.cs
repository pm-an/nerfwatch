using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class HarbourTests : ApiTest
{
    private const string Board = "/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z";

    private Task<HttpResponseMessage> CloseAsync(string from, string to) =>
        Client.PostAsJsonAsync("/api/closures", new { from, to, reason = "Dredging" });

    private static IEnumerable<string?> Names(JsonNode calls) => calls.AsArray().Select(call => (string?)call!["vesselName"]);

    [Test]
    public async Task Shows_the_seed_with_the_tide_on_either_side()
    {
        var board = await GetAsync("/api/board?from=2027-03-01T01:00:00Z&to=2027-03-01T13:00:00Z");

        string[] berths = ["A", "B", "C"];
        string[] points = ["2027-03-01T00:20:00Z", "2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z"];
        Assert.Multiple(() =>
        {
            Assert.That(board["berths"]!.AsArray().Select(berth => (string?)berth!["code"]), Is.EqualTo(berths));
            Assert.That(board["tides"]!.AsArray().Select(tide => (string?)tide!["at"]), Is.EqualTo(points));
            Assert.That((int)board["rules"]![0]!["transitMinutes"]!, Is.EqualTo(60));
        });
    }

    [Test]
    public async Task Shows_planned_calls_whose_transits_reach_the_period_and_no_cancelled_ones()
    {
        var planned = await CreateCallAsync("Planned");
        await PlanAsync(planned, "B", "2027-03-01T16:45:00Z");
        var cancelled = await CreateCallAsync("Gone");
        await Client.PostAsJsonAsync($"/api/calls/{Id(cancelled)}/cancel", new { expectedRevision = 1 });
        await CreateCallAsync("Waiting");

        var before = await GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-01T15:45:00Z");
        var touching = await GetAsync("/api/board?from=2027-03-01T20:44:00Z&to=2027-03-02T00:00:00Z");

        string[] waiting = ["Waiting"];
        Assert.That(Names(before["calls"]!), Is.EquivalentTo(waiting));
        string[] both = ["Waiting", "Planned"];
        Assert.That(Names(touching["calls"]!), Is.EquivalentTo(both));
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-02T00:00:00Z")]
    public async Task Refuses_a_bad_period(string query)
    {
        await ProblemAsync(await Client.GetAsync("/api/board" + query), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Closure_sends_overlapped_calls_back_and_frees_their_time()
    {
        var call = await CreateCallAsync("First");
        await PlanAsync(call, "B", "2027-03-01T16:45:00Z");

        var answer = await ReadAsync(await CloseAsync("2027-03-01T16:00:00Z", "2027-03-01T16:30:00Z"), HttpStatusCode.Created);

        var affected = answer["affectedCalls"]!.AsArray().Single()!;
        Assert.That((string?)affected["status"], Is.EqualTo("NeedsReplan"));
        Assert.That((string?)affected["plannedBerth"], Is.EqualTo("B"));
        var other = await CreateCallAsync("Second");
        await ReadAsync(await PlanAsync(other, "B", "2027-03-01T17:30:00Z"), HttpStatusCode.OK);
        Assert.That(await JournalAsync(), Is.EqualTo((5, 5)));
    }

    [Test]
    public async Task Proposes_a_day_plan_without_saving_it_then_saves_it_whole()
    {
        await CreateCallAsync("One");
        await CreateCallAsync("Two");
        await CreateCallAsync("Never", draught: 20);

        var proposal = await GetAsync("/api/day-plan");

        Assert.That(proposal["stays"]!.AsArray(), Has.Count.EqualTo(2));
        Assert.That(proposal["leftOut"]!.AsArray(), Has.Count.EqualTo(1));
        Assert.That((int)proposal["cost"]!, Is.GreaterThan(4320));
        Assert.That(await JournalAsync(), Is.EqualTo((3, 3)));

        var saved = await ReadAsync(
            await Client.PutAsJsonAsync("/api/day-plan", new { stays = proposal["stays"] }), HttpStatusCode.OK);

        Assert.That(saved["calls"]!.AsArray().Select(call => (string?)call!["id"]),
            Is.EqualTo(proposal["stays"]!.AsArray().Select(stay => (string?)stay!["callId"])));
        Assert.That(await JournalAsync(), Is.EqualTo((5, 5)));
    }

    [Test]
    public async Task Saves_no_stay_of_a_day_plan_when_one_breaks_a_rule()
    {
        var good = await CreateCallAsync("Good");
        var bad = await CreateCallAsync("Bad");

        var response = await SaveAsync(
            (good, "B", "2027-03-01T16:45:00Z", 1), (bad, "B", "2027-03-01T17:00:00Z", 1));

        var problem = await ProblemAsync(response, HttpStatusCode.UnprocessableEntity);
        string[] codes = ["berth.occupied", "channel.busy"];
        Assert.That(problem["violations"]!.AsArray().Select(code => (string?)code),
            Is.EquivalentTo(codes));
        Assert.That(await JournalAsync(), Is.EqualTo((2, 2)));
    }

    [Test]
    public async Task Lets_two_planned_calls_swap_places()
    {
        var first = await CreateCallAsync("First", stayMinutes: 120, draught: 4);
        var second = await CreateCallAsync("Second", stayMinutes: 120, draught: 4);
        await ReadAsync(await PlanAsync(first, "A", "2027-03-01T05:00:00Z"), HttpStatusCode.OK);
        await ReadAsync(await PlanAsync(second, "C", "2027-03-01T17:00:00Z"), HttpStatusCode.OK);

        var response = await SaveAsync(
            (first, "C", "2027-03-01T17:00:00Z", 2), (second, "A", "2027-03-01T05:00:00Z", 2));

        await ReadAsync(response, HttpStatusCode.OK);
    }

    [Test]
    public async Task Refuses_a_day_plan_with_the_same_call_twice_or_none()
    {
        var call = await CreateCallAsync();

        await ProblemAsync(await SaveAsync(), HttpStatusCode.BadRequest);
        await ProblemAsync(
            await SaveAsync((call, "A", "2027-03-01T05:00:00Z", 1), (call, "C", "2027-03-01T17:00:00Z", 1)),
            HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Extreme_calls_and_closures_do_not_stop_the_board_or_the_day_plan()
    {
        await CreateCallAsync("Last", requested: "9999-12-31T23:59:59Z", stayMinutes: 20160);
        await CreateCallAsync("First", requested: "0001-01-01T00:00:00Z");
        var ordinary = await CreateCallAsync("Ordinary");
        await ReadAsync(await CloseAsync("0001-01-01T00:00:00Z", "0001-01-02T00:00:00Z"), HttpStatusCode.Created);

        await GetAsync(Board);
        var proposal = await GetAsync("/api/day-plan");
        await GetAsync($"/api/calls/{Id(ordinary)}/suggestion");

        Assert.That(proposal["stays"]!.AsArray(), Has.Count.EqualTo(1));
    }

    private Task<HttpResponseMessage> SaveAsync(params (JsonNode Call, string Berth, string Arrival, int Revision)[] stays) =>
        Client.PutAsJsonAsync("/api/day-plan", new
        {
            stays = stays.Select(stay => new
            {
                callId = Id(stay.Call), berth = stay.Berth, arrival = stay.Arrival, expectedRevision = stay.Revision,
            }),
        });
}

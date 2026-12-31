using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class DayPlanTests : ApiTest
{
    private const string Address = "/api/day-plan";

    [Test]
    public async Task Nothing_to_plan_costs_nothing() =>
        Assert.That((await GetAsync(Address)).ToJsonString(), Is.EqualTo("""{"stays":[],"leftOut":[],"cost":0}"""));

    [Test]
    public async Task A_proposal_saves_nothing_and_can_be_accepted_as_it_is()
    {
        var early = await CreateAsync(Ship("Early", draught: 2, requestedArrival: "2027-03-01T06:00:00Z", priority: 2));
        var hit = await PlannedAsync(Ship("Hit", draught: 2), "A", "2027-03-01T10:00:00Z");
        await CloseAsync("2027-03-01T09:00:00Z", "2027-03-01T09:30:00Z");
        var tooLong = await CreateAsync(Ship("Too long", length: 500));

        var plan = await GetAsync(Address);

        Assert.Multiple(() =>
        {
            Assert.That(plan["stays"]!.AsArray().Select(stay => (string?)stay!["callId"]), Is.EquivalentTo(new[] { (string?)early["id"], (string?)hit["id"] }));
            Assert.That(plan["stays"]!.AsArray().Select(stay => (string?)stay!["arrival"]), Is.Ordered);
            Assert.That(TextsOf(plan["leftOut"]), Is.EqualTo(new[] { (string?)tooLong["id"] }));
            Assert.That((int?)plan["cost"], Is.GreaterThanOrEqualTo(4320));
        });
        await AssertRecordedChangesAsync(5);

        var saved = await ReadAsync(await SaveAsync(plan["stays"]!));

        Assert.That(
            saved["calls"]!.AsArray().Select(call => ((string?)call!["id"], (string?)call["status"], (string?)call["plannedArrival"])),
            Is.EqualTo(plan["stays"]!.AsArray().Select(stay => ((string?)stay!["callId"], "Planned", (string?)stay["arrival"]))));
        await AssertRecordedChangesAsync(7);
    }

    [Test]
    public async Task Two_planned_ships_swap_places_in_one_request()
    {
        var one = await PlannedAsync(Ship("One", draught: 2, stayMinutes: 60), "A", "2027-03-01T10:00:00Z");
        var two = await PlannedAsync(Ship("Two", draught: 2, stayMinutes: 60), "B", "2027-03-01T15:00:00Z");

        var saved = await ReadAsync(await SaveAsync([Stay(one, "B", "2027-03-01T15:00:00Z"), Stay(two, "A", "2027-03-01T10:00:00Z")]));

        Assert.That(saved["calls"]!.AsArray().Select(call => (string?)call!["plannedBerth"]), Is.EqualTo(List("B", "A")));
    }

    [Test]
    public async Task One_broken_stay_stops_them_all_and_every_code_is_named_once()
    {
        var one = await CreateAsync(Ship("One", draught: 2));
        var two = await CreateAsync(Ship("Two", draught: 2));
        var three = await CreateAsync(Ship("Three", length: 100, draught: 2));

        var problem = await AssertProblemAsync(
            await SaveAsync([Stay(one, "A", "2027-03-01T10:00:00Z"), Stay(two, "A", "2027-03-01T10:30:00Z"), Stay(three, "B", "2027-03-01T17:00:00Z")]),
            HttpStatusCode.UnprocessableEntity);

        Assert.That(TextsOf(problem["violations"]), Is.EquivalentTo(List("channel.busy", "berth.occupied", "berth.length")));
        await AssertRecordedChangesAsync(3);
    }

    [Test]
    public async Task Checks_run_in_the_order_400_404_409_422()
    {
        var stale = await CreateAsync(Ship("Stale"));
        stale["revision"] = 7;
        var cancelled = await ReadAsync(await CancelAsync(await CreateAsync(Ship("Cancelled"))));
        var unknown = new JsonObject { ["id"] = Guid.NewGuid().ToString(), ["revision"] = 1 };
        const string LowWater = "2027-03-01T12:45:00Z";

        await AssertProblemAsync(await SaveAsync([]), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await SaveAsync([Stay(unknown, "A", LowWater), Stay(stale, "X", LowWater)]), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await SaveAsync([Stay(stale, "A", LowWater), Stay(stale, "B", LowWater)]), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await SaveAsync([Stay(stale, "A", LowWater), Stay(unknown, "A", LowWater)]), HttpStatusCode.NotFound);
        await AssertProblemAsync(await SaveAsync([Stay(stale, "A", LowWater)]), HttpStatusCode.Conflict);
        await AssertProblemAsync(await SaveAsync([Stay(cancelled, "A", LowWater)]), HttpStatusCode.Conflict);
    }

    [TestCase("""{"stays":null}""")]
    [TestCase("""{"stays":[null]}""")]
    [TestCase("""{"stays":[{}]}""")]
    [TestCase("""{}""")]
    [TestCase("""[]""")]
    [TestCase("""null""")]
    public async Task A_malformed_plan_is_refused(string body) =>
        await AssertProblemAsync(await SendAsync(HttpMethod.Put, Address, body), HttpStatusCode.BadRequest);

    [Test]
    public async Task Absurd_calls_do_not_stop_the_others()
    {
        await CreateAsync(Ship("First", requestedArrival: "0001-01-01T00:00:00Z"));
        await CreateAsync(Ship("Last", requestedArrival: "9999-12-31T23:59:59.9999999Z", stayMinutes: 20160));
        await CreateAsync(Ship("Giant", length: decimal.MaxValue, draught: decimal.MaxValue));
        var normal = await CreateAsync(Ship("Normal"));

        var plan = await GetAsync(Address);

        Assert.That(plan["stays"]!.AsArray().Select(stay => (string?)stay!["callId"]), Is.EqualTo(new[] { (string?)normal["id"] }));
        foreach (var call in (await GetAsync(BoardPeriod))["calls"]!.AsArray())
        {
            await GetAsync($"/api/calls/{call!["id"]}/suggestion");
        }
    }

    private static JsonObject Stay(JsonNode call, string berth, string arrival) =>
        new() { ["callId"] = (string?)call["id"], ["berth"] = berth, ["arrival"] = arrival, ["expectedRevision"] = (int?)call["revision"] };

    private Task<HttpResponseMessage> SaveAsync(params JsonNode[] stays) => SaveAsync(new JsonArray(stays));

    private Task<HttpResponseMessage> SaveAsync(JsonNode stays) => Client.PutAsJsonAsync(Address, new { stays });
}

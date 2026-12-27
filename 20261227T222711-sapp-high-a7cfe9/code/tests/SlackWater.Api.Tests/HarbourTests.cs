using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class HarbourTests : ApiFixture
{
    private const string FirstTwoDays = "/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z";

    [Test]
    public async Task Shows_the_seeded_harbour_with_the_nearest_tide_points()
    {
        var board = await GetAsync("/api/board?from=2027-03-01T07:00:00Z&to=2027-03-01T13:00:00Z");

        Assert.That(board.GetProperty("berths").EnumerateArray().Select(berth => Text(berth, "code")), Is.EqualTo((string[])["A", "B", "C"]));
        Assert.That(
            board.GetProperty("tides").EnumerateArray().Select(point => Text(point, "at")),
            Is.EqualTo((string[])["2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z"]));
        var rules = board.GetProperty("rules").EnumerateArray().Single();
        Assert.That(rules.GetProperty("transitMinutes").GetInt32(), Is.EqualTo(60));
    }

    [TestCase("")]
    [TestCase("?from=2027-03-02T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-02T00:00:00Z")]
    [TestCase("?from=yesterday&to=2027-03-01T00:00:00Z")]
    public async Task Refuses_an_impossible_period(string query)
    {
        await ReadAsync(await Client.GetAsync(new Uri("/api/board" + query, UriKind.Relative)), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Shows_a_planned_call_while_its_transits_touch_the_period()
    {
        var call = await CreateAsync();
        await ReadAsync(await PlanAsync(call, "A", "2027-03-01T08:00:00Z"), HttpStatusCode.OK);

        Assert.That(await CallsBetween("2027-03-01T11:00:00Z", "2027-03-01T12:00:00Z"), Is.Empty);
        Assert.That(await CallsBetween("2027-03-01T10:59:00Z", "2027-03-01T12:00:00Z"), Has.Length.EqualTo(1));
        Assert.That(await CallsBetween("2027-03-01T06:00:00Z", "2027-03-01T07:00:00Z"), Is.Empty);
        Assert.That(await CallsBetween("2027-03-01T06:00:00Z", "2027-03-01T07:01:00Z"), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task Asks_for_a_new_plan_when_a_closure_overlaps_a_transit()
    {
        var hit = await CreateAsync();
        var spared = await CreateAsync();
        await ReadAsync(await PlanAsync(hit, "A", "2027-03-01T08:00:00Z"), HttpStatusCode.OK);
        await ReadAsync(await PlanAsync(spared, "C", "2027-03-01T17:00:00Z"), HttpStatusCode.OK);

        var answer = await ReadAsync(
            await Client.PostAsJsonAsync(
                "/api/closures", new { from = "2027-03-01T07:30:00Z", to = "2027-03-01T07:45:00Z", reason = "Dredging" }),
            HttpStatusCode.Created);

        var affected = answer.GetProperty("affectedCalls").EnumerateArray().Single();
        Assert.That(Id(affected), Is.EqualTo(Id(hit)));
        Assert.That(Text(affected, "status"), Is.EqualTo("NeedsReplan"));
        Assert.That(Text(affected, "plannedBerth"), Is.EqualTo("A"));
        var history = await GetAsync($"/api/calls/{Id(hit)}/history");
        Assert.That(Text(history[0], "kind"), Is.EqualTo("ClosureAffected"));
    }

    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T08:00:00Z", "Dredging")]
    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T09:00:00Z", "")]
    public async Task Refuses_an_invalid_closure(string from, string to, string reason)
    {
        await ReadAsync(await Client.PostAsJsonAsync("/api/closures", new { from, to, reason }), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Proposes_a_day_plan_without_saving_it_and_saves_it_on_request()
    {
        await CreateAsync();
        await CreateAsync();
        var tooDeep = await CreateAsync(NewCall(draught: 20));

        var proposal = await GetAsync("/api/day-plan");

        Assert.That(proposal.GetProperty("stays").GetArrayLength(), Is.EqualTo(2));
        Assert.That(proposal.GetProperty("leftOut").EnumerateArray().Select(id => id.GetString()), Is.EqualTo((string[])[Id(tooDeep)]));
        Assert.That(proposal.GetProperty("cost").GetInt32(), Is.GreaterThanOrEqualTo(4320));
        Assert.That(await CountAsync($"SELECT count(*) AS \"Value\" FROM calls WHERE \"Status\" = 'Planned'"), Is.Zero);

        var saved = await ReadAsync(
            await Client.PutAsJsonAsync("/api/day-plan", new { stays = proposal.GetProperty("stays") }), HttpStatusCode.OK);

        Assert.That(saved.GetProperty("calls").EnumerateArray().Select(call => Text(call, "status")), Is.All.EqualTo("Planned"));
        Assert.That(await CountAsync($"SELECT count(*) AS \"Value\" FROM outbox_messages"), Is.EqualTo(5));
    }

    [Test]
    public async Task Lets_two_calls_swap_places_in_one_request()
    {
        var first = await ReadAsync(await PlanAsync(await CreateAsync(), "A", "2027-03-01T08:00:00Z"), HttpStatusCode.OK);
        var second = await ReadAsync(await PlanAsync(await CreateAsync(), "C", "2027-03-01T17:00:00Z"), HttpStatusCode.OK);

        var saved = await ReadAsync(
            await SaveAsync(Stay(second, "A", "2027-03-01T08:00:00Z"), Stay(first, "C", "2027-03-01T17:00:00Z")),
            HttpStatusCode.OK);

        Assert.That(saved.GetProperty("calls").EnumerateArray().Select(Id), Is.EqualTo((string[])[Id(second), Id(first)]));
    }

    [Test]
    public async Task Saves_no_stay_when_one_breaks_a_rule()
    {
        var first = await CreateAsync();
        var second = await CreateAsync();

        var problem = await ReadAsync(
            await SaveAsync(Stay(first, "A", "2027-03-01T08:00:00Z"), Stay(second, "A", "2027-03-01T08:00:00Z")),
            HttpStatusCode.UnprocessableEntity);

        Assert.That(Violations(problem), Is.EquivalentTo((string[])["berth.occupied", "channel.busy"]));
        Assert.That(await CountAsync($"SELECT count(*) AS \"Value\" FROM calls WHERE \"Revision\" > 1"), Is.Zero);
    }

    [TestCase("""{"stays":[]}""")]
    [TestCase("""{"stays":[null]}""")]
    [TestCase("""{}""")]
    public async Task Refuses_a_day_plan_without_stays(string body)
    {
        await ReadAsync(await SendJsonAsync(HttpMethod.Put, "/api/day-plan", body), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Refuses_a_call_twice_and_looks_for_unknown_calls_before_old_revisions()
    {
        var call = await CreateAsync();
        var stale = new { callId = Id(call), berth = "A", arrival = "2027-03-01T08:00:00Z", expectedRevision = 7 };
        var unknown = new { callId = Guid.NewGuid(), berth = "A", arrival = "2027-03-01T08:00:00Z", expectedRevision = 1 };

        await ReadAsync(await SaveAsync(stale, stale), HttpStatusCode.BadRequest);
        await ReadAsync(await SaveAsync(stale, unknown), HttpStatusCode.NotFound);
        await ReadAsync(await SaveAsync(stale), HttpStatusCode.Conflict);
    }

    private static object Stay(JsonElement call, string berth, string arrival) =>
        new { callId = Id(call), berth, arrival, expectedRevision = call.GetProperty("revision").GetInt32() };

    private Task<HttpResponseMessage> SaveAsync(params object[] stays) => Client.PutAsJsonAsync("/api/day-plan", new { stays });

    private async Task<JsonElement[]> CallsBetween(string from, string to) =>
        [.. (await GetAsync($"/api/board?from={from}&to={to}")).GetProperty("calls").EnumerateArray()];
}

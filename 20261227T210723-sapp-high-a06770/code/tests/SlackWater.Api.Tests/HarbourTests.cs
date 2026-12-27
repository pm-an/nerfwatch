using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class HarbourTests : ApiTest
{
    private Task<JsonElement> BoardAsync(string from, string to) => GetAsync($"/api/board?from={from}&to={to}");

    private Task<HttpResponseMessage> CloseAsync(string from, string to, string reason = "Dredging") =>
        Client.PostAsJsonAsync("/api/closures", new { from, to, reason });

    private async Task<JsonElement> PlannedAsync(string vessel, string berth, string arrival)
    {
        var call = await CreateAsync(NewCall(vessel, draught: 3));
        return await ReadAsync(await PlanAsync(call, berth, arrival), HttpStatusCode.OK);
    }

    [Test]
    public async Task An_empty_database_starts_with_the_seed()
    {
        var board = await BoardAsync("2027-03-01T07:00:00Z", "2027-03-01T13:00:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(Texts(board.GetProperty("berths"), "code"), Is.EqualTo(Words("A", "B", "C")));
            Assert.That(
                Texts(board.GetProperty("tides"), "at"),
                Is.EqualTo(Words("2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z")));
            Assert.That(board.GetProperty("rules")[0].GetProperty("transitMinutes").GetInt32(), Is.EqualTo(60));
        });
    }

    // The visit of the planned ship lasts from 05:00 to 10:00, transits included.
    [TestCase("2027-03-01T04:00:00Z", "2027-03-01T05:00:00Z", false)]
    [TestCase("2027-03-01T04:00:00Z", "2027-03-01T05:01:00Z", true)]
    [TestCase("2027-03-01T09:59:00Z", "2027-03-01T12:00:00Z", true)]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T12:00:00Z", false)]
    public async Task The_board_has_the_visits_that_overlap_it(string from, string to, bool shown)
    {
        await PlannedAsync("Planned", "A", "2027-03-01T06:00:00Z");
        await CreateAsync(NewCall("Waiting"));
        var gone = await CreateAsync(NewCall("Gone"));
        await Client.PostAsJsonAsync($"/api/calls/{Id(gone)}/cancel", new { expectedRevision = 1 });

        var calls = (await BoardAsync(from, to)).GetProperty("calls");

        Assert.That(
            Texts(calls, "vesselName"),
            Is.EquivalentTo(shown ? Words("Planned", "Waiting") : ["Waiting"]));
    }

    [TestCase("")]
    [TestCase("?from=2027-03-01T00:00:00Z")]
    [TestCase("?from=yesterday&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-02T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("?from=2027-03-01T00:00:00Z&to=2027-04-01T00:00:01Z")]
    public async Task A_board_needs_a_period_of_at_most_31_days(string query) =>
        await ProblemAsync(
            await Client.GetAsync(new Uri("/api/board" + query, UriKind.Relative)), HttpStatusCode.BadRequest);

    [Test]
    public async Task A_closure_sends_the_ships_it_hits_back_to_be_planned()
    {
        var hit = await PlannedAsync("Hit", "A", "2027-03-01T06:00:00Z");
        await PlannedAsync("Between", "C", "2027-03-01T16:45:00Z");

        var answer = await ReadAsync(
            await CloseAsync("2027-03-01T05:59:00Z", "2027-03-01T08:00:00Z"), HttpStatusCode.Created);
        var affected = answer.GetProperty("affectedCalls");
        var history = await GetAsync($"/api/calls/{Id(hit)}/history");
        var replacement = await CreateAsync(NewCall("Replacement", draught: 3));

        Assert.Multiple(() =>
        {
            Assert.That(Texts(affected, "vesselName"), Is.EqualTo(Words("Hit")));
            Assert.That(Text(affected[0], "status"), Is.EqualTo("NeedsReplan"));
            Assert.That(Text(affected[0], "plannedBerth"), Is.EqualTo("A"));
            Assert.That(Text(history[0], "kind"), Is.EqualTo("ClosureAffected"));
        });
        // The hit ship no longer blocks its berth.
        await ReadAsync(await PlanAsync(replacement, "A", "2027-03-01T09:00:00Z"), HttpStatusCode.OK);
    }

    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T08:00:00Z", "Storm")]
    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T09:00:00Z", "")]
    public async Task A_closure_needs_a_period_and_a_reason(string from, string to, string reason) =>
        await ProblemAsync(await CloseAsync(from, to, reason), HttpStatusCode.BadRequest);

    [Test]
    public async Task The_day_plan_is_proposed_and_then_saved_as_a_whole()
    {
        await CreateAsync(NewCall("First", draught: 3, priority: 2));
        await CreateAsync(NewCall("Second", draught: 3, priority: 5));
        var never = await CreateAsync(NewCall("Never", length: 500));

        var proposal = await GetAsync("/api/day-plan");
        var untouched = await CountAsync("SELECT count(*) FROM calls WHERE \"Status\" = 'Waiting'");
        var saved = await ReadAsync(
            await Client.PutAsJsonAsync("/api/day-plan", new { stays = proposal.GetProperty("stays") }), HttpStatusCode.OK);

        Assert.Multiple(async () =>
        {
            Assert.That(untouched, Is.EqualTo(3));
            Assert.That(proposal.GetProperty("leftOut")[0].GetString(), Is.EqualTo(Id(never)));
            // One ship waits an hour for the channel at priority 2, and one of priority 1 never fits.
            Assert.That(proposal.GetProperty("cost").GetInt32(), Is.EqualTo((2 * 60) + 4320));
            Assert.That(
                Texts(saved.GetProperty("calls"), "id"), Is.EqualTo(Texts(proposal.GetProperty("stays"), "callId")));
            Assert.That(Texts(saved.GetProperty("calls"), "status"), Is.All.EqualTo("Planned"));
            Assert.That(await CountAsync("SELECT count(*) FROM outbox_messages"), Is.EqualTo(5));
        });
    }

    [Test]
    public async Task Two_planned_calls_may_swap_places_in_one_request()
    {
        var first = await PlannedAsync("First", "A", "2027-03-01T06:00:00Z");
        var second = await PlannedAsync("Second", "C", "2027-03-01T16:45:00Z");
        object[] stays =
        [
            new { callId = Id(first), berth = "C", arrival = "2027-03-01T16:45:00Z", expectedRevision = 2 },
            new { callId = Id(second), berth = "A", arrival = "2027-03-01T06:00:00Z", expectedRevision = 2 },
        ];

        var saved = await ReadAsync(await Client.PutAsJsonAsync("/api/day-plan", new { stays }), HttpStatusCode.OK);

        Assert.That(Texts(saved.GetProperty("calls"), "plannedBerth"), Is.EqualTo(Words("C", "A")));
    }

    [Test]
    public async Task A_day_plan_with_one_bad_stay_saves_none()
    {
        var first = await CreateAsync(NewCall("First", draught: 3));
        var second = await CreateAsync(NewCall("Second", draught: 3));
        object Stay(string id, string berth, int revision = 1) =>
            new { callId = id, berth, arrival = "2027-03-01T16:45:00Z", expectedRevision = revision };
        Task<HttpResponseMessage> Save(params object[] stays) => Client.PutAsJsonAsync("/api/day-plan", new { stays });

        var broken = await ProblemAsync(
            await Save(Stay(Id(first), "B"), Stay(Id(second), "B")), HttpStatusCode.UnprocessableEntity);

        Assert.That(
            broken.GetProperty("violations").EnumerateArray().Select(code => code.GetString()),
            Is.EquivalentTo(Words("berth.occupied", "channel.busy")));
        await ProblemAsync(await Save(), HttpStatusCode.BadRequest);
        await ProblemAsync(await Save(Stay(Id(first), "A"), Stay(Id(first), "B")), HttpStatusCode.BadRequest);
        await ProblemAsync(await Save([null!]), HttpStatusCode.BadRequest);
        await ProblemAsync(await Save(Stay(Guid.NewGuid().ToString(), "A", 7)), HttpStatusCode.NotFound);
        await ProblemAsync(await Save(Stay(Id(first), "A"), Stay(Id(second), "C", 7)), HttpStatusCode.Conflict);
        Assert.That(await CountAsync("SELECT count(*) FROM call_events"), Is.EqualTo(2));
    }

    [Test]
    public async Task Unusual_calls_and_closures_do_not_stop_the_others()
    {
        await CreateAsync(NewCall("Early", requested: "0001-01-01T00:00:00Z"));
        await CreateAsync(NewCall("Late", requested: "9999-12-31T23:59:59.9999999Z", stayMinutes: 20160));
        await CreateAsync(NewCall("Deep", length: 7e27, draught: 7e27));
        var normal = await CreateAsync(NewCall("Normal"));
        await ReadAsync(
            await CloseAsync("0001-01-01T00:00:00Z", "0001-01-02T00:00:00Z"), HttpStatusCode.Created);
        await ReadAsync(
            await CloseAsync("9999-01-01T00:00:00Z", "9999-12-31T23:59:59.999999Z"), HttpStatusCode.Created);

        var board = await BoardAsync("2027-03-01T00:00:00Z", "2027-03-03T00:00:00Z");
        var proposal = await GetAsync("/api/day-plan");
        var suggestion = await GetAsync($"/api/calls/{Id(normal)}/suggestion");

        Assert.Multiple(async () =>
        {
            Assert.That(board.GetProperty("calls").GetArrayLength(), Is.EqualTo(4));
            Assert.That(Texts(proposal.GetProperty("stays"), "callId"), Is.EqualTo(new[] { Id(normal) }));
            Assert.That(Text(suggestion.GetProperty("slot"), "berth"), Is.EqualTo("B"));
            foreach (var id in Texts(board.GetProperty("calls"), "id"))
            {
                await GetAsync($"/api/calls/{id}/suggestion");
            }
        });
        await BoardAsync("0001-01-01T00:00:00Z", "0001-01-02T00:00:00Z");
        await BoardAsync("9999-12-30T00:00:00Z", "9999-12-31T23:59:59.999999Z");
    }
}

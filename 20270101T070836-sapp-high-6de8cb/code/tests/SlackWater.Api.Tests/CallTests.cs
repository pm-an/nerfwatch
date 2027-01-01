using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiFixture
{
    private static readonly string[] NewestFirst = ["Planned", "Created"];
    private static readonly string[] TooShallow = ["channel.depth", "berth.depth"];
    private static readonly HttpStatusCode[] OneWinner = [HttpStatusCode.OK, HttpStatusCode.UnprocessableEntity];

    [Test]
    public async Task A_new_call_waits_with_priority_one_and_answers_in_utc()
    {
        var call = await CreateAsync(NewCall(requested: "2027-03-01T12:00:00+02:00"));

        Assert.Multiple(() =>
        {
            Assert.That(Text(call, "status"), Is.EqualTo("Waiting"));
            Assert.That(Text(call, "requestedArrival"), Is.EqualTo("2027-03-01T10:00:00Z"));
            Assert.That(call.GetProperty("priority").GetInt32(), Is.EqualTo(1));
            Assert.That(call.GetProperty("revision").GetInt32(), Is.EqualTo(1));
        });
    }

    [TestCase("")]
    [TestCase("a\0b")]
    public async Task A_name_that_cannot_be_kept_is_refused(string name) =>
        await ProblemAsync(
            await Client.PostAsJsonAsync("/api/calls", NewCall(vessel: name)), HttpStatusCode.BadRequest);

    [TestCase(29, HttpStatusCode.BadRequest)]
    [TestCase(30, HttpStatusCode.Created)]
    [TestCase(20160, HttpStatusCode.Created)]
    [TestCase(20161, HttpStatusCode.BadRequest)]
    public async Task The_stay_has_limits(int minutes, HttpStatusCode expected) =>
        await ReadAsync(await Client.PostAsJsonAsync("/api/calls", NewCall(stayMinutes: minutes)), expected);

    [TestCase("not json")]
    [TestCase("null")]
    [TestCase("{}")]
    [TestCase("""{"vesselName":"x","length":1e400}""")]
    public async Task A_body_that_is_no_call_is_a_problem(string body) =>
        await ProblemAsync(await PostRawAsync("/api/calls", body), HttpStatusCode.BadRequest);

    [Test]
    public async Task The_suggestion_can_be_accepted_and_is_remembered()
    {
        var call = await CreateAsync(NewCall());

        var slot = (await GetAsync($"/api/calls/{Id(call)}/suggestion")).GetProperty("slot");
        var planned = await ReadAsync(
            await PlanAsync(call, Text(slot, "berth"), Text(slot, "arrival")), HttpStatusCode.OK);
        var history = await GetAsync($"/api/calls/{Id(call)}/history");

        Assert.Multiple(async () =>
        {
            Assert.That(Text(slot, "berth"), Is.EqualTo("B"));
            Assert.That(Text(slot, "arrival"), Is.EqualTo("2027-03-01T16:45:00Z"));
            Assert.That(Text(planned, "status"), Is.EqualTo("Planned"));
            Assert.That(planned.GetProperty("revision").GetInt32(), Is.EqualTo(2));
            Assert.That(
                history.EnumerateArray().Select(entry => Text(entry, "kind")),
                Is.EqualTo(NewestFirst));
            Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task A_plan_that_breaks_rules_names_them_and_changes_nothing()
    {
        var call = await CreateAsync(NewCall());

        var problem = await ProblemAsync(
            await PlanAsync(call, "B", "2027-03-01T12:00:00Z"), HttpStatusCode.UnprocessableEntity);

        Assert.Multiple(async () =>
        {
            Assert.That(
                problem.GetProperty("violations").EnumerateArray().Select(code => code.GetString()),
                Is.EquivalentTo(TooShallow));
            Assert.That(await CountAsync("call_events"), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task A_second_move_of_a_planned_call_is_a_replan()
    {
        var call = await CreateAsync(NewCall(draught: 3));
        await ReadAsync(await PlanAsync(call, "A", "2027-03-01T10:00:00Z"), HttpStatusCode.OK);

        await ReadAsync(await PlanAsync(call, "C", "2027-03-01T11:00:00Z", revision: 2), HttpStatusCode.OK);

        var history = await GetAsync($"/api/calls/{Id(call)}/history");
        Assert.That(Text(history[0], "kind"), Is.EqualTo("Replanned"));
    }

    [Test]
    public async Task A_stale_revision_is_a_conflict()
    {
        var call = await CreateAsync(NewCall(draught: 3));
        await ReadAsync(await PlanAsync(call, "A", "2027-03-01T10:00:00Z"), HttpStatusCode.OK);

        await ProblemAsync(await PlanAsync(call, "C", "2027-03-01T11:00:00Z"), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task A_cancelled_call_cannot_be_planned_or_cancelled_again()
    {
        var call = await CreateAsync(NewCall(draught: 3));
        var cancel = $"/api/calls/{Id(call)}/cancel";
        await ReadAsync(await Client.PostAsJsonAsync(cancel, new { expectedRevision = 1 }), HttpStatusCode.OK);

        await ProblemAsync(await PlanAsync(call, "A", "2027-03-01T10:00:00Z", revision: 2), HttpStatusCode.Conflict);
        await ProblemAsync(await Client.PostAsJsonAsync(cancel, new { expectedRevision = 2 }), HttpStatusCode.Conflict);
    }

    [TestCase("Z")]
    [TestCase("\0")]
    public async Task An_unknown_berth_is_refused_before_the_call_is_looked_up(string berth) =>
        await ProblemAsync(
            await Client.PutAsJsonAsync(
                $"/api/calls/{Guid.NewGuid()}/plan",
                new { berth, arrival = "2027-03-01T10:00:00Z", expectedRevision = 1 }),
            HttpStatusCode.BadRequest);

    [TestCase("suggestion")]
    [TestCase("history")]
    public async Task An_unknown_call_is_not_found(string part) =>
        await ProblemAsync(
            await Client.GetAsync(new Uri($"/api/calls/{Guid.NewGuid()}/{part}", UriKind.Relative)),
            HttpStatusCode.NotFound);

    [Test]
    public async Task Two_requests_for_the_same_slot_never_both_succeed()
    {
        for (var round = 0; round < 5; round++)
        {
            await EmptyTheHarbour();
            var first = await CreateAsync(NewCall(draught: 3));
            var second = await CreateAsync(NewCall(draught: 3));

            var answers = await Task.WhenAll(
                PlanAsync(first, "A", "2027-03-01T10:00:00Z"), PlanAsync(second, "A", "2027-03-01T10:00:00Z"));

            Assert.That(
                answers.Select(answer => answer.StatusCode),
                Is.EquivalentTo(OneWinner));
        }
    }
}

using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTest
{
    [Test]
    public async Task A_new_call_waits_with_utc_times()
    {
        var call = await CreateAsync(requested: "2027-03-01T08:00:00+02:00", priority: 3);

        Assert.That(Text(call["status"]), Is.EqualTo("Waiting"));
        Assert.That(Text(call["requestedArrival"]), Is.EqualTo("2027-03-01T06:00:00Z"));
        Assert.That(call["revision"]!.GetValue<int>(), Is.EqualTo(1));
        Assert.That(call["priority"]!.GetValue<int>(), Is.EqualTo(3));
        Assert.That(call["plannedBerth"], Is.Null);
    }

    [Test]
    public async Task The_suggestion_can_be_planned_and_is_recorded()
    {
        var call = await CreateAsync(requested: "2027-03-01T10:00:00Z", draught: 6.4);
        var slot = (await GetAsync($"/api/calls/{Id(call)}/suggestion"))["slot"]!;
        Assert.That(Text(slot["arrival"]), Is.EqualTo("2027-03-01T16:45:00Z"));

        var planned = await PlannedAsync(call, Text(slot["berth"]), Text(slot["arrival"]));
        var moved = await PlannedAsync(planned, "C", "2027-03-01T17:00:00Z");

        Assert.That(Text(moved["status"]), Is.EqualTo("Planned"));
        Assert.That(moved["revision"]!.GetValue<int>(), Is.EqualTo(3));
        var history = await GetAsync($"/api/calls/{Id(call)}/history");
        Assert.That(Texts(history, "kind"), Is.EqualTo((string[])["Replanned", "Planned", "Created"]));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(3));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(3));
    }

    [Test]
    public async Task A_plan_that_breaks_rules_names_them_and_changes_nothing()
    {
        var call = await CreateAsync(draught: 6.4);

        var problem = await ReadAsync(await PlanAsync(call, "B", "2027-03-01T10:00:00Z"), HttpStatusCode.UnprocessableEntity);

        Assert.That(Violations(problem), Is.EqualTo((string[])["channel.depth", "berth.depth"]));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(1));
        Assert.That((await GetAsync(Board))["calls"]![0]!["revision"]!.GetValue<int>(), Is.EqualTo(1));
    }

    [Test]
    public async Task Checks_run_in_the_order_input_existence_revision_rules()
    {
        var call = await CreateAsync();
        var unknown = $"/api/calls/{Guid.NewGuid()}/plan";

        var badBerth = await Client.PutAsJsonAsync(unknown, new { berth = "Z", arrival = "2027-03-01T06:00:00Z", expectedRevision = 1 });
        var noCall = await Client.PutAsJsonAsync(unknown, new { berth = "A", arrival = "2027-03-01T06:00:00Z", expectedRevision = 1 });
        var stale = await PlanAsync(call, "B", "2027-03-01T12:00:00Z", revision: 7);

        await ReadAsync(badBerth, HttpStatusCode.BadRequest);
        await ReadAsync(noCall, HttpStatusCode.NotFound);
        await ReadAsync(stale, HttpStatusCode.Conflict);
    }

    [Test]
    public async Task A_cancelled_call_cannot_be_planned_or_cancelled_again()
    {
        var call = await CreateAsync();
        var cancel = $"/api/calls/{Id(call)}/cancel";

        var cancelled = await ReadAsync(await Client.PostAsJsonAsync(cancel, new { expectedRevision = 1 }), HttpStatusCode.OK);

        Assert.That(Text(cancelled["status"]), Is.EqualTo("Cancelled"));
        await ReadAsync(await PlanAsync(cancelled, "C", "2027-03-01T06:00:00Z"), HttpStatusCode.Conflict);
        await ReadAsync(await Client.PostAsJsonAsync(cancel, new { expectedRevision = 2 }), HttpStatusCode.Conflict);
        Assert.That((await GetAsync(Board))["calls"]!.AsArray(), Is.Empty);
    }

    [Test]
    public async Task Competing_plans_for_the_channel_never_both_succeed()
    {
        var calls = new[] { await CreateAsync(), await CreateAsync(), await CreateAsync(), await CreateAsync() };
        var berths = new[] { "A", "B", "C", "A" };

        var answers = await Task.WhenAll(calls.Select((call, index) => PlanAsync(call, berths[index], "2027-03-01T06:00:00Z")));

        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(3));
    }

    [TestCase("""{"vesselName":"","length":80,"draught":4,"needsShorePower":false,"requestedArrival":"2027-03-01T06:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"a\u0000b","length":80,"draught":4,"needsShorePower":false,"requestedArrival":"2027-03-01T06:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"a\ud800","length":80,"draught":4,"needsShorePower":false,"requestedArrival":"2027-03-01T06:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":null,"length":80,"draught":4,"needsShorePower":false,"requestedArrival":"2027-03-01T06:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"x","length":0,"draught":4,"needsShorePower":false,"requestedArrival":"2027-03-01T06:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"x","length":80,"draught":1e400,"needsShorePower":false,"requestedArrival":"2027-03-01T06:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"x","length":80,"draught":4,"needsShorePower":false,"requestedArrival":"tomorrow","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"x","length":80,"draught":4,"needsShorePower":false,"requestedArrival":"2027-03-01T06:00:00Z","stayMinutes":29}""")]
    [TestCase("""{"vesselName":"x","length":80,"draught":4,"needsShorePower":false,"requestedArrival":"2027-03-01T06:00:00Z","stayMinutes":20161}""")]
    [TestCase("""{"vesselName":"x","length":80,"draught":4,"needsShorePower":false,"requestedArrival":"2027-03-01T06:00:00Z","stayMinutes":60,"priority":6}""")]
    [TestCase("""{"vesselName":"x","length":80,"draught":4,"requestedArrival":"2027-03-01T06:00:00Z","stayMinutes":60}""")]
    [TestCase("not json")]
    [TestCase("null")]
    [TestCase("")]
    public async Task Invalid_input_is_a_400(string body)
    {
        await ReadAsync(await SendAsync(HttpMethod.Post, "/api/calls", body), HttpStatusCode.BadRequest);

        Assert.That(await CountAsync("ship_calls"), Is.Zero);
    }

    [TestCase("GET", "/nowhere", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/not-an-id/history", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/00000000-0000-0000-0000-000000000001/history", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/00000000-0000-0000-0000-000000000001/suggestion", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/calls", HttpStatusCode.MethodNotAllowed)]
    public async Task Every_refusal_is_a_problem_document(string method, string path, HttpStatusCode expected)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Add("Accept", "text/html");

        await ReadAsync(await Client.SendAsync(request), expected);
    }

    [Test]
    public async Task A_body_that_is_not_json_by_type_is_a_problem_document()
    {
        using var content = new StringContent("hello", System.Text.Encoding.UTF8, "text/plain");

        await ReadAsync(await Client.PostAsync("/api/calls", content), HttpStatusCode.UnsupportedMediaType);
    }

    [Test]
    public async Task A_body_in_another_character_set_than_it_claims_is_a_400()
    {
        using var content = new ByteArrayContent("{\"vesselName\":1}"u8.ToArray()[..15]);
        content.Headers.TryAddWithoutValidation("Content-Type", "application/json; charset=utf-16");

        await ReadAsync(await Client.PostAsync("/api/calls", content), HttpStatusCode.BadRequest);
    }

    [TestCase("0001-01-01T00:00:00Z")]
    [TestCase("9999-12-31T23:59:59.9999999Z")]
    public async Task A_call_at_the_edge_of_the_calendar_stops_nothing(string requested)
    {
        var odd = await CreateAsync(requested: requested, stayMinutes: 20160, draught: 1e28);
        await CreateAsync();

        var suggestion = await GetAsync($"/api/calls/{Id(odd)}/suggestion");
        var dayPlan = await GetAsync("/api/day-plan");

        Assert.That(suggestion["slot"], Is.Null);
        Assert.That(dayPlan["stays"]!.AsArray(), Has.Count.EqualTo(1));
        Assert.That(dayPlan["leftOut"]!.AsArray(), Has.Count.EqualTo(1));
        Assert.That((await GetAsync(Board))["calls"]!.AsArray(), Has.Count.EqualTo(2));
    }

    [Test]
    public async Task Health_answers_while_the_database_does() =>
        Assert.That((await Client.GetAsync("/health")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
}

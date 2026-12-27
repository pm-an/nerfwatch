using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiFixture
{
    [Test]
    public async Task Creates_a_waiting_call_in_utc_with_priority_one()
    {
        var call = await CreateAsync(NewCall("2027-03-01T10:00:00+02:00"));

        Assert.That(Text(call, "requestedArrival"), Is.EqualTo("2027-03-01T08:00:00Z"));
        Assert.That(Text(call, "status"), Is.EqualTo("Waiting"));
        Assert.That(call.GetProperty("priority").GetInt32(), Is.EqualTo(1));
        Assert.That(call.GetProperty("revision").GetInt32(), Is.EqualTo(1));
        Assert.That(call.GetProperty("plannedBerth").ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Null));
    }

    [TestCase("""{"vesselName":"","length":80,"draught":3,"needsShorePower":false,"requestedArrival":"2027-03-01T08:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"A\u0000","length":80,"draught":3,"needsShorePower":false,"requestedArrival":"2027-03-01T08:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"\ud800","length":80,"draught":3,"needsShorePower":false,"requestedArrival":"2027-03-01T08:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":null,"length":80,"draught":3,"needsShorePower":false,"requestedArrival":"2027-03-01T08:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"A","draught":3,"needsShorePower":false,"requestedArrival":"2027-03-01T08:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"A","length":0,"draught":3,"needsShorePower":false,"requestedArrival":"2027-03-01T08:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"A","length":1e400,"draught":3,"needsShorePower":false,"requestedArrival":"2027-03-01T08:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"A","length":80,"draught":3,"needsShorePower":false,"requestedArrival":"tomorrow","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"A","length":80,"draught":3,"needsShorePower":false,"requestedArrival":"9999-12-31T23:00:00-14:00","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"A","length":80,"draught":3,"needsShorePower":false,"requestedArrival":"2027-03-01T08:00:00Z","stayMinutes":29}""")]
    [TestCase("""{"vesselName":"A","length":80,"draught":3,"needsShorePower":false,"requestedArrival":"2027-03-01T08:00:00Z","stayMinutes":20161}""")]
    [TestCase("""{"vesselName":"A","length":80,"draught":3,"needsShorePower":false,"requestedArrival":"2027-03-01T08:00:00Z","stayMinutes":60,"priority":6}""")]
    [TestCase("not json")]
    [TestCase("null")]
    [TestCase("")]
    public async Task Refuses_invalid_input(string body)
    {
        await ReadAsync(await SendJsonAsync(HttpMethod.Post, "/api/calls", body), HttpStatusCode.BadRequest);
    }

    [TestCase("0001-01-01T00:00:00Z")]
    [TestCase("9999-12-31T23:59:59.9999999Z")]
    public async Task Keeps_serving_everything_after_an_extreme_but_accepted_call(string requested)
    {
        var call = await CreateAsync(new
        {
            vesselName = "Far",
            length = 79228162514264337593543950335m,
            draught = 79228162514264337593543950335m,
            needsShorePower = false,
            requestedArrival = requested,
            stayMinutes = 20160,
        });
        await ReadAsync(
            await Client.PostAsJsonAsync("/api/closures", new { from = "0001-01-01T00:00:00Z", to = "9999-12-31T23:59:59Z", reason = "All" }),
            HttpStatusCode.Created);

        await GetAsync($"/api/calls/{Id(call)}/suggestion");
        await GetAsync("/api/day-plan");
        await GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z");
        await GetAsync("/api/board?from=0001-01-01T00:00:00Z&to=0001-01-02T00:00:00Z");
        await ReadAsync(await PlanAsync(call, "A", requested), HttpStatusCode.UnprocessableEntity);
    }

    [Test]
    public async Task Suggests_the_first_slot_of_the_worked_example()
    {
        var call = await CreateAsync(NewCall("2027-03-01T10:00:00Z", stayMinutes: 180, draught: 6.4m));

        var slot = (await GetAsync($"/api/calls/{Id(call)}/suggestion")).GetProperty("slot");

        Assert.That(Text(slot, "berth"), Is.EqualTo("B"));
        Assert.That(Text(slot, "arrival"), Is.EqualTo("2027-03-01T16:45:00Z"));
    }

    [Test]
    public async Task Plans_and_replans_a_call_and_keeps_its_history()
    {
        var call = await CreateAsync();

        var planned = await ReadAsync(await PlanAsync(call, "A", "2027-03-01T08:00:00Z"), HttpStatusCode.OK);
        var moved = await ReadAsync(await PlanAsync(planned, "C", "2027-03-01T08:30:00Z"), HttpStatusCode.OK);

        Assert.That(Text(moved, "plannedBerth"), Is.EqualTo("C"));
        Assert.That(moved.GetProperty("revision").GetInt32(), Is.EqualTo(3));
        var history = await GetAsync($"/api/calls/{Id(call)}/history");
        Assert.That(history.EnumerateArray().Select(line => Text(line, "kind")), Is.EqualTo((string[])["Replanned", "Planned", "Created"]));
        Assert.That(await CountAsync($"SELECT count(*) AS \"Value\" FROM call_events"), Is.EqualTo(3));
        Assert.That(await CountAsync($"SELECT count(*) AS \"Value\" FROM outbox_messages"), Is.EqualTo(3));
    }

    [Test]
    public async Task Names_every_broken_rule_and_changes_nothing()
    {
        var call = await CreateAsync(NewCall(draught: 7.5m));

        var problem = await ReadAsync(await PlanAsync(call, "B", "2027-03-01T12:45:00Z"), HttpStatusCode.UnprocessableEntity);

        Assert.That(Violations(problem), Is.EquivalentTo((string[])["channel.depth", "berth.depth"]));
        Assert.That(await CountAsync($"SELECT count(*) AS \"Value\" FROM call_events"), Is.EqualTo(1));
    }

    [Test]
    public async Task Checks_input_then_call_then_revision_then_rules()
    {
        var call = await CreateAsync();
        var unknown = $"/api/calls/{Guid.NewGuid()}/plan";

        await ReadAsync(
            await Client.PutAsJsonAsync(unknown, new { berth = "Z", arrival = "2027-03-01T08:00:00Z", expectedRevision = 1 }),
            HttpStatusCode.BadRequest);
        await ReadAsync(
            await Client.PutAsJsonAsync(unknown, new { berth = "A", arrival = "2027-03-01T08:00:00Z", expectedRevision = 1 }),
            HttpStatusCode.NotFound);
        await ReadAsync(await PlanAsync(call, "B", "2027-03-01T00:00:00Z", revision: 9), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Refuses_to_plan_or_cancel_a_cancelled_call()
    {
        var call = await CreateAsync();
        var cancel = $"/api/calls/{Id(call)}/cancel";

        var cancelled = await ReadAsync(await Client.PostAsJsonAsync(cancel, new { expectedRevision = 1 }), HttpStatusCode.OK);

        Assert.That(Text(cancelled, "status"), Is.EqualTo("Cancelled"));
        await ReadAsync(await PlanAsync(cancelled, "A", "2027-03-01T08:00:00Z"), HttpStatusCode.Conflict);
        await ReadAsync(await Client.PostAsJsonAsync(cancel, new { expectedRevision = 2 }), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Never_lets_two_competing_plans_both_succeed()
    {
        JsonElement[] calls = [await CreateAsync(), await CreateAsync(), await CreateAsync(), await CreateAsync()];

        var answers = await Task.WhenAll(calls.Select(call => PlanAsync(call, "A", "2027-03-01T08:00:00Z")));

        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(3));
    }

    [TestCase("GET", "/api/nothing", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/calls", HttpStatusCode.MethodNotAllowed)]
    [TestCase("GET", "/api/calls/not-an-id/history", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/8a8c0d52-7a3b-4a43-9a25-6d0d8b0b9b41/history", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/8a8c0d52-7a3b-4a43-9a25-6d0d8b0b9b41/suggestion", HttpStatusCode.NotFound)]
    public async Task Answers_errors_with_a_problem_document(string method, string url, HttpStatusCode status)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        request.Headers.Add("Accept", "text/html");

        await ReadAsync(await Client.SendAsync(request), status);
    }

    [Test]
    public async Task Answers_a_body_that_is_not_json_with_a_problem_document()
    {
        using var content = new StringContent("vesselName=A");

        await ReadAsync(await Client.PostAsync(new Uri("/api/calls", UriKind.Relative), content), HttpStatusCode.UnsupportedMediaType);
    }

    [Test]
    public async Task Is_healthy_when_the_database_answers()
    {
        var answer = await Client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.That(answer.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}

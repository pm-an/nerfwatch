using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTest
{
    [Test]
    public async Task A_new_call_waits_with_its_times_in_utc()
    {
        var call = await CreateAsync(new
        {
            vesselName = "Tern",
            length = 80,
            draught = 6.4,
            needsShorePower = false,
            requestedArrival = "2027-03-01T12:00:00+02:00",
            stayMinutes = 180,
        });

        Assert.Multiple(() =>
        {
            Assert.That(Text(call, "status"), Is.EqualTo("Waiting"));
            Assert.That(Text(call, "requestedArrival"), Is.EqualTo("2027-03-01T10:00:00Z"));
            Assert.That(call.GetProperty("priority").GetInt32(), Is.EqualTo(1));
            Assert.That(call.GetProperty("revision").GetInt32(), Is.EqualTo(1));
            Assert.That(call.GetProperty("plannedBerth").ValueKind, Is.EqualTo(JsonValueKind.Null));
        });
    }

    [TestCase("""{"length":80,"draught":6,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":null,"length":80,"draught":6,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"","length":80,"draught":6,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"a\u0000b","length":80,"draught":6,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"\ud800","length":80,"draught":6,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"T","length":0,"draught":6,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"T","length":80,"draught":-1,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"T","length":1e400,"draught":6,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"T","length":80,"draught":6,"needsShorePower":false,"requestedArrival":"tomorrow","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"T","length":80,"draught":6,"needsShorePower":false,"requestedArrival":"0001-01-01T00:00:00+14:00","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"T","length":80,"draught":6,"needsShorePower":false,"requestedArrival":1,"stayMinutes":60}""")]
    [TestCase("""{"vesselName":"T","length":80,"draught":6,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":29}""")]
    [TestCase("""{"vesselName":"T","length":80,"draught":6,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":20161}""")]
    [TestCase("""{"vesselName":"T","length":80,"draught":6,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60,"priority":6}""")]
    [TestCase("""{"vesselName":"T","length":80,"draught":6,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60,"priority":1.5}""")]
    [TestCase("""{"vesselName":"T","length":"80","draught":6,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""")]
    [TestCase("not json")]
    [TestCase("null")]
    [TestCase("")]
    public async Task Invalid_input_is_a_bad_request_and_saves_nothing(string body)
    {
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");

        await ProblemAsync(await Client.PostAsync(new Uri("/api/calls", UriKind.Relative), content), HttpStatusCode.BadRequest);

        Assert.That(await CountAsync("SELECT count(*) FROM calls"), Is.Zero);
    }

    [TestCase("2027-03-01T10:00:00Z", 180, "B", "2027-03-01T16:45:00Z")]
    [TestCase("2027-03-01T08:00:00Z", 540, "A", "2027-03-01T08:00:00Z")]
    public async Task The_suggestion_follows_the_water(string requested, int stay, string berth, string arrival)
    {
        var call = await CreateAsync(NewCall(requested: requested, stayMinutes: stay));

        var slot = (await GetAsync($"/api/calls/{Id(call)}/suggestion")).GetProperty("slot");

        Assert.That((Text(slot, "berth"), Text(slot, "arrival")), Is.EqualTo((berth, arrival)));
    }

    [Test]
    public async Task There_may_be_no_slot()
    {
        var call = await CreateAsync(NewCall(stayMinutes: 300));

        var suggestion = await GetAsync($"/api/calls/{Id(call)}/suggestion");

        Assert.That(suggestion.GetProperty("slot").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [Test]
    public async Task Planning_and_replanning_are_saved_with_their_history()
    {
        var call = await CreateAsync(NewCall());

        var planned = await ReadAsync(await PlanAsync(call, "B", "2027-03-01T16:45:00Z"), HttpStatusCode.OK);
        var moved = await ReadAsync(await PlanAsync(call, "A", "2027-03-01T16:45:00Z", 2), HttpStatusCode.OK);
        var history = await GetAsync($"/api/calls/{Id(call)}/history");

        Assert.Multiple(async () =>
        {
            Assert.That(Text(planned, "status"), Is.EqualTo("Planned"));
            Assert.That(moved.GetProperty("revision").GetInt32(), Is.EqualTo(3));
            Assert.That(Texts(history, "kind"), Is.EqualTo(Words("Replanned", "Planned", "Created")));
            Assert.That(await CountAsync("SELECT count(*) FROM call_events"), Is.EqualTo(3));
            Assert.That(await CountAsync("SELECT count(*) FROM outbox_messages"), Is.EqualTo(3));
        });
    }

    [Test]
    public async Task A_plan_that_breaks_rules_names_them_and_changes_nothing()
    {
        var call = await CreateAsync(NewCall(length: 100));

        var problem = await ProblemAsync(
            await PlanAsync(call, "B", "2027-03-01T12:00:00Z"), HttpStatusCode.UnprocessableEntity);

        Assert.Multiple(async () =>
        {
            Assert.That(
                problem.GetProperty("violations").EnumerateArray().Select(code => code.GetString()),
                Is.EquivalentTo(Words("berth.length", "channel.depth", "berth.depth")));
            Assert.That(await CountAsync("SELECT count(*) FROM call_events"), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Plan_checks_run_in_the_order_input_existence_revision_rules()
    {
        var call = await CreateAsync(NewCall());
        var unknown = $"/api/calls/{Guid.NewGuid()}/plan";
        var noBerth = new { berth = "Z", arrival = "2027-03-01T12:00:00Z", expectedRevision = 9 };
        var badRules = new { berth = "B", arrival = "2027-03-01T12:00:00Z", expectedRevision = 9 };

        await ProblemAsync(await Client.PutAsJsonAsync(unknown, noBerth), HttpStatusCode.BadRequest);
        await ProblemAsync(await Client.PutAsJsonAsync(unknown, badRules), HttpStatusCode.NotFound);
        await ProblemAsync(await Client.PutAsJsonAsync($"/api/calls/{Id(call)}/plan", badRules), HttpStatusCode.Conflict);
        await ProblemAsync(
            await Client.PutAsJsonAsync($"/api/calls/{Id(call)}/plan", new { berth = "B" }), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task A_cancelled_call_can_be_neither_planned_nor_cancelled_again()
    {
        var call = await CreateAsync(NewCall());
        var cancel = $"/api/calls/{Id(call)}/cancel";

        var cancelled = await ReadAsync(
            await Client.PostAsJsonAsync(cancel, new { expectedRevision = 1 }), HttpStatusCode.OK);

        Assert.That(Text(cancelled, "status"), Is.EqualTo("Cancelled"));
        await ProblemAsync(await Client.PostAsJsonAsync(cancel, new { expectedRevision = 2 }), HttpStatusCode.Conflict);
        await ProblemAsync(await PlanAsync(call, "B", "2027-03-01T16:45:00Z", 2), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Ships_that_compete_for_one_slot_never_both_get_it()
    {
        var calls = new List<JsonElement>();
        for (var i = 0; i < 6; i++)
        {
            calls.Add(await CreateAsync(NewCall($"Ship {i}")));
        }

        var answers = await Task.WhenAll(calls.Select(call => PlanAsync(call, "B", "2027-03-01T16:45:00Z")));

        Assert.That(
            answers.Select(answer => answer.StatusCode).Order(),
            Is.EqualTo(Enumerable.Repeat(HttpStatusCode.UnprocessableEntity, 5).Prepend(HttpStatusCode.OK)));
    }

    [TestCase("/api/calls/00000000-0000-0000-0000-000000000001/suggestion")]
    [TestCase("/api/calls/00000000-0000-0000-0000-000000000001/history")]
    [TestCase("/api/calls/17/history")]
    [TestCase("/api/nowhere")]
    public async Task Unknown_things_are_not_found(string path) =>
        await ProblemAsync(await Client.GetAsync(new Uri(path, UriKind.Relative)), HttpStatusCode.NotFound);

    [Test]
    public async Task Wrong_method_and_wrong_content_are_problem_documents()
    {
        await ProblemAsync(await Client.DeleteAsync(new Uri("/api/calls", UriKind.Relative)), HttpStatusCode.MethodNotAllowed);
        using var text = new StringContent("hello");
        await ProblemAsync(
            await Client.PostAsync(new Uri("/api/calls", UriKind.Relative), text), HttpStatusCode.UnsupportedMediaType);
    }

    [Test]
    public async Task Health_answers_when_the_database_does() =>
        Assert.That((await Client.GetAsync(new Uri("/health", UriKind.Relative))).StatusCode, Is.EqualTo(HttpStatusCode.OK));
}

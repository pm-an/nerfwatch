using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Api.Tests;

public class CallTests : ApiTest
{
    [Test]
    public async Task An_empty_database_gets_the_schema_and_the_seed()
    {
        var board = await BoardAsync(March(1, 0), March(3, 0));

        string[] seeded = ["A", "B", "C"];
        Assert.Multiple(async () =>
        {
            Assert.That(board.Berths.Select(berth => berth.Code), Is.EqualTo(seeded));
            Assert.That(board.Rules.Single().TransitMinutes, Is.EqualTo(60));
            Assert.That(board.Tides[0].At, Is.EqualTo(March(1, 0, 20)));
            Assert.That(board.Tides[^1].At, Is.EqualTo(March(3, 1, 50)), "one point beyond the period");
            Assert.That((await Client.GetAsync("/health")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        });
    }

    [Test]
    public async Task A_new_call_waits_and_is_recorded_with_its_message()
    {
        var response = await Client.PostAsync("/api/calls", Raw(
            """{"vesselName":"Skua","length":80,"draught":6.4,"needsShorePower":false,"requestedArrival":"2027-03-01T11:00:00+01:00","stayMinutes":180}"""));
        var text = await response.Content.ReadAsStringAsync();
        var call = await ReadAsync<CallResponse>(response);

        Assert.Multiple(async () =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(text, Does.Contain("\"requestedArrival\":\"2027-03-01T10:00:00Z\""));
            Assert.That(text, Does.Contain("\"status\":\"Waiting\""));
            Assert.That(call.Priority, Is.EqualTo(1));
            Assert.That(call.Revision, Is.EqualTo(1));
            var history = await GetAsync<List<EventResponse>>($"/api/calls/{call.Id}/history");
            Assert.That(history.Select(entry => entry.Kind), Is.EqualTo(new[] { CallEventKind.Created }));
            Assert.That(await QueryAsync(db => db.Outbox.CountAsync()), Is.EqualTo(1));
        });
    }

    [TestCase("""{"vesselName":""}""")]
    [TestCase("""{"vesselName":"S","length":0,"draught":1,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"S","length":1,"draught":1,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":29}""")]
    [TestCase("""{"vesselName":"S","length":1,"draught":1,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60,"priority":6}""")]
    [TestCase("""{"vesselName":"S","length":1,"draught":1,"needsShorePower":false,"stayMinutes":60}""")]
    [TestCase("""{"vesselName":"S","length":"1","draught":1,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"a\u0000b","length":1,"draught":1,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"\ud800","length":1,"draught":1,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"S","length":1e400,"draught":1,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"S","length":1,"draught":1,"needsShorePower":false,"requestedArrival":"0001-01-01T00:00:00+05:00","stayMinutes":60}""")]
    [TestCase("""{"vesselName":"S","length":1,"draught":1,"needsShorePower":false,"requestedArrival":"tomorrow","stayMinutes":60}""")]
    [TestCase("not json")]
    [TestCase("null")]
    [TestCase("")]
    public async Task Invalid_input_is_a_problem_document(string body)
    {
        await AssertProblemAsync(await Client.PostAsync("/api/calls", Raw(body)), HttpStatusCode.BadRequest);
        Assert.That(await QueryAsync(db => db.Calls.CountAsync()), Is.Zero);
    }

    [Test]
    public async Task Every_refusal_is_a_problem_document()
    {
        Client.DefaultRequestHeaders.Add("Accept", "text/html");

        await AssertProblemAsync(await Client.GetAsync("/nowhere"), HttpStatusCode.NotFound);
        await AssertProblemAsync(await Client.DeleteAsync("/api/calls"), HttpStatusCode.MethodNotAllowed);
        await AssertProblemAsync(await Client.PostAsync("/api/calls", Raw("x", "text/plain")), HttpStatusCode.UnsupportedMediaType);
        await AssertProblemAsync(await Client.GetAsync($"/api/calls/{Guid.NewGuid()}/history"), HttpStatusCode.NotFound);
        await AssertProblemAsync(await Client.GetAsync($"/api/calls/{Guid.NewGuid()}/suggestion"), HttpStatusCode.NotFound);
        await AssertProblemAsync(await Client.PostAsync("/api/calls", Raw("{}")), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task The_suggestion_is_the_first_slot_the_water_allows()
    {
        var shortStay = await CreateAsync(NewCall(March(1, 10)));
        var noSlot = await CreateAsync(NewCall(March(1, 10), stayMinutes: 300));

        var slot = await GetAsync<SuggestionResponse>($"/api/calls/{shortStay.Id}/suggestion");
        var none = await GetAsync<SuggestionResponse>($"/api/calls/{noSlot.Id}/suggestion");

        Assert.Multiple(() =>
        {
            Assert.That(slot.Slot, Is.EqualTo(new SlotResponse("B", March(1, 16, 45))));
            Assert.That(none.Slot, Is.Null);
        });
    }

    [Test]
    public async Task Planning_saves_the_stay_and_raises_the_revision()
    {
        var call = await CreateAsync(NewCall(March(1, 10)));

        var planned = await ReadAsync<CallResponse>(await PlanAsync(call, "B", March(1, 16, 45)));
        var moved = await ReadAsync<CallResponse>(await PlanAsync(planned, "A", March(1, 16, 45)));

        Assert.Multiple(async () =>
        {
            Assert.That(planned.Status, Is.EqualTo(CallStatus.Planned));
            Assert.That(planned.Revision, Is.EqualTo(2));
            Assert.That(moved.PlannedBerth, Is.EqualTo("A"));
            var history = await GetAsync<List<EventResponse>>($"/api/calls/{call.Id}/history");
            Assert.That(
                history.Select(entry => entry.Kind),
                Is.EqualTo(new[] { CallEventKind.Replanned, CallEventKind.Planned, CallEventKind.Created }));
            Assert.That(await QueryAsync(db => db.Outbox.CountAsync()), Is.EqualTo(3));
        });
    }

    [Test]
    public async Task A_broken_rule_is_named_and_changes_nothing()
    {
        var call = await CreateAsync(NewCall(March(1, 10), length: 100));

        var response = await PlanAsync(call, "B", March(1, 10));
        var problem = await ReadAsync<JsonElement>(response);

        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity);
        string[] broken = ["berth.length", "channel.depth", "berth.depth"];
        Assert.Multiple(async () =>
        {
            Assert.That(
                problem.GetProperty("violations").EnumerateArray().Select(code => code.GetString()),
                Is.EquivalentTo(broken));
            Assert.That(await QueryAsync(db => db.Events.CountAsync()), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task The_checks_of_a_plan_come_in_order()
    {
        var call = await CreateAsync(NewCall(March(1, 10)));
        var unknown = call with { Id = Guid.NewGuid() };

        await AssertProblemAsync(await PlanAsync(unknown, "Z", March(1, 10)), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await PlanAsync(unknown, "A", March(1, 10)), HttpStatusCode.NotFound);
        await AssertProblemAsync(await PlanAsync(call, "A", March(1, 10), revision: 7), HttpStatusCode.Conflict);
        await AssertProblemAsync(await PlanAsync(call, "A", March(1, 10)), HttpStatusCode.UnprocessableEntity);
    }

    [Test]
    public async Task A_cancelled_call_can_neither_be_planned_nor_cancelled_again()
    {
        var call = await CreateAsync(NewCall(March(1, 10)));
        var response = await Client.PostAsJsonAsync($"/api/calls/{call.Id}/cancel", new { expectedRevision = 1 });
        var cancelled = await ReadAsync<CallResponse>(response);

        Assert.That(cancelled.Status, Is.EqualTo(CallStatus.Cancelled));
        await AssertProblemAsync(await PlanAsync(cancelled, "B", March(1, 16, 45)), HttpStatusCode.Conflict);
        await AssertProblemAsync(
            await Client.PostAsJsonAsync($"/api/calls/{call.Id}/cancel", new { expectedRevision = 2 }), HttpStatusCode.Conflict);
        Assert.That((await BoardAsync(March(1, 0), March(3, 0))).Calls, Is.Empty);
    }

    [Test]
    public async Task Competing_plans_for_the_same_water_never_both_succeed()
    {
        var calls = new List<CallResponse>();
        for (var index = 0; index < 6; index++)
        {
            calls.Add(await CreateAsync(NewCall(March(1, 10), name: $"Ship {index}")));
        }

        var responses = await Task.WhenAll(calls.Select(call => PlanAsync(call, "B", March(1, 16, 45))));

        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(responses.Count(response => response.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(5));
    }
}

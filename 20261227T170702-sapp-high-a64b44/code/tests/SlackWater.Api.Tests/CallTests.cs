using System.Net;
using System.Net.Http.Json;
using System.Text;
using SlackWater.Application.Calls;
using SlackWater.Domain.Calls;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTest
{
    private const string Valid =
        """{"vesselName":"Tern","length":80,"draught":6.4,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":180}""";

    [Test]
    public async Task New_call_waits_with_revision_1_and_priority_1()
    {
        var response = await PostCallAsync(Valid);

        var call = await HarbourApi.ReadAsync<CallResponse>(response, HttpStatusCode.Created);
        Assert.That(call with { Id = Guid.Empty }, Is.EqualTo(new CallResponse(
            Guid.Empty, "Tern", 80, 6.4m, false, Utc("2027-03-01 10:00"), 180, 1, CallStatus.Waiting, null, null, 1)));
    }

    [TestCase("\"Tern\"", "\"\"")]
    [TestCase("\"Tern\"", "null")]
    [TestCase("\"Tern\"", "\"Te\\u0000rn\"")]
    [TestCase("\"Tern\"", "\"Te\\ud800rn\"")]
    [TestCase("\"vesselName\":\"Tern\",", "")]
    [TestCase("\"length\":80", "\"length\":0")]
    [TestCase("\"length\":80", "\"length\":\"80\"")]
    [TestCase("\"length\":80", "\"length\":1e99")]
    [TestCase("\"draught\":6.4", "\"draught\":-1")]
    [TestCase("\"needsShorePower\":false,", "")]
    [TestCase("2027-03-01T10:00:00Z", "tomorrow")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":29")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":20161")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":99999999999")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":180,\"priority\":0")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":180,\"priority\":6")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":180,\"priority\":2.5")]
    [TestCase("}", "")]
    public async Task Invalid_input_is_refused_and_saves_nothing(string part, string replacement)
    {
        var response = await PostCallAsync(Valid.Replace(part, replacement, StringComparison.Ordinal));

        await HarbourApi.ReadProblemAsync(response, 400);
        Assert.That(await Api.Database.CountAsync("call_events"), Is.Zero);
    }

    [TestCase(100, 201)]
    [TestCase(101, 400)]
    public async Task Vessel_names_have_at_most_100_characters_however_wide(int length, int status)
    {
        var name = string.Concat(Enumerable.Repeat("🚢", length));

        var response = await PostCallAsync(Valid.Replace("Tern", name, StringComparison.Ordinal));

        Assert.That((int)response.StatusCode, Is.EqualTo(status));
    }

    [Test]
    public async Task Extreme_but_valid_calls_do_not_stop_the_others()
    {
        await Api.CreateCallAsync("9999-12-31T23:59:59.9999999Z");
        await Api.CreateCallAsync("0001-01-01T00:00:00Z", 336);
        var giant = await Api.CreateCallAsync("2027-03-01T08:00Z", draught: 79228162514264337593543950335m, length: 79228162514264337593543950335m);
        var normal = await Api.CreateCallAsync("2027-03-01T08:00Z");

        Assert.That((await Api.BoardAsync()).Calls, Has.Count.EqualTo(4));
        Assert.That(await Api.SuggestionAsync(giant.Id), Is.Null);
        Assert.That(await Api.SuggestionAsync(normal.Id), Is.EqualTo(new SlotResponse("B", Utc("2027-03-01 08:00"))));
        Assert.That((await Api.DayPlanAsync()).Stays.Select(stay => stay.CallId), Is.EqualTo(new[] { normal.Id }));
        Assert.That(
            await HarbourApi.ReadViolationsAsync(await Api.TryPlanAsync(giant.Id, "A", "9999-12-31T23:59:59Z", 1)), Does.Contain("tide.unknown"));
    }

    [Test]
    public async Task Suggestion_follows_the_worked_examples()
    {
        var threeHours = await Api.CreateCallAsync("2027-03-01T10:00Z", 3, 6.4m);
        var fiveHours = await Api.CreateCallAsync("2027-03-01T10:00Z", 5, 6.4m);
        var nineHours = await Api.CreateCallAsync("2027-03-01T08:00Z", 9, 6.4m);

        Assert.That(await Api.SuggestionAsync(threeHours.Id), Is.EqualTo(new SlotResponse("B", Utc("2027-03-01 16:45"))));
        Assert.That(await Api.SuggestionAsync(fiveHours.Id), Is.Null);
        Assert.That(await Api.SuggestionAsync(nineHours.Id), Is.EqualTo(new SlotResponse("A", Utc("2027-03-01 08:00"))));
    }

    [Test]
    public async Task Cancelled_call_frees_its_slot_and_cannot_change_again()
    {
        var call = await Api.PlanAsync(await Api.CreateCallAsync("2027-03-01T08:00Z"), "A", "2027-03-01T08:00Z");
        var next = await Api.CreateCallAsync("2027-03-01T08:00Z");

        var cancelled = await HarbourApi.ReadAsync<CallResponse>(await Api.TryCancelAsync(call.Id, call.Revision));

        Assert.That((cancelled.Status, cancelled.Revision), Is.EqualTo((CallStatus.Cancelled, 3)));
        await Api.PlanAsync(next, "A", "2027-03-01T08:00Z");
        await HarbourApi.ReadProblemAsync(await Api.TryCancelAsync(call.Id, 3), 409);
        await HarbourApi.ReadProblemAsync(await Api.TryPlanAsync(call.Id, "C", "2027-03-01T18:00Z", 3), 409);
    }

    [Test]
    public async Task Cancelling_needs_the_latest_revision_and_a_known_call()
    {
        var call = await Api.CreateCallAsync("2027-03-01T08:00Z");

        await HarbourApi.ReadProblemAsync(await Api.TryCancelAsync(call.Id, 0), 409);
        await HarbourApi.ReadProblemAsync(await Api.TryCancelAsync(Guid.NewGuid(), 1), 404);
        await HarbourApi.ReadProblemAsync(await Api.Client.PostAsJsonAsync($"/api/calls/{call.Id}/cancel", new { }), 400);
        Assert.That(await Api.HistoryAsync(call.Id), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task History_lists_every_change_newest_first_with_an_outbox_message_each()
    {
        var call = await Api.CreateCallAsync("2027-03-01T08:00Z");
        call = await Api.PlanAsync(call, "A", "2027-03-01T08:00Z");
        await Api.TryCloseAsync("2027-03-01T07:00Z", "2027-03-01T08:00Z");
        call = await Api.PlanAsync(call with { Revision = 3 }, "C", "2027-03-01T17:00Z");
        await Api.TryCancelAsync(call.Id, call.Revision);

        var history = await Api.HistoryAsync(call.Id);

        Assert.That(history.Select(entry => entry.Kind), Is.EqualTo(new[]
        {
            CallEventKind.Cancelled, CallEventKind.Replanned, CallEventKind.ClosureAffected, CallEventKind.Planned, CallEventKind.Created,
        }));
        Assert.That(history[1].Details, Does.Contain("C").And.Contain("2027-03-01 17:00"));
        Assert.That(await Api.Database.CountAsync("outbox_messages"), Is.EqualTo(5));
    }

    [TestCase("suggestion")]
    [TestCase("history")]
    public async Task Unknown_calls_are_not_found(string part) =>
        await HarbourApi.ReadProblemAsync(await Api.Client.GetAsync(new Uri($"/api/calls/{Guid.NewGuid()}/{part}", UriKind.Relative)), 404);

    private async Task<HttpResponseMessage> PostCallAsync(string json)
    {
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        return await Api.Client.PostAsync(new Uri("/api/calls", UriKind.Relative), content);
    }
}

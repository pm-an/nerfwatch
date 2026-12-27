using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

internal sealed class CallTests : ApiTest
{
    private static readonly string[] FullHistory = ["Cancelled", "Replanned", "ClosureAffected", "Replanned", "Planned", "Created"];

    [Test]
    public async Task A_new_call_waits_with_the_default_priority()
    {
        var call = await CreateAsync(NewCall(requested: "2027-03-01T10:00:00+02:00"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That((string)call["status"]!, Is.EqualTo("Waiting"));
            Assert.That((string)call["requestedArrival"]!, Is.EqualTo(Morning));
            Assert.That((int)call["priority"]!, Is.EqualTo(1));
            Assert.That((int)call["revision"]!, Is.EqualTo(1));
            Assert.That(call["plannedBerth"], Is.Null);
            Assert.That((await HistoryAsync(call)).Single(), Is.EqualTo("Created"));
        }
    }

    [TestCase("vesselName", "\"\"")]
    [TestCase("vesselName", "null")]
    [TestCase("vesselName", "\"nul\\u0000l\"")]
    [TestCase("vesselName", "\"\\ud800\"")]
    [TestCase("length", "0")]
    [TestCase("length", "\"80\"")]
    [TestCase("length", "1e400")]
    [TestCase("draught", "-1")]
    [TestCase("stayMinutes", "29")]
    [TestCase("stayMinutes", "20161")]
    [TestCase("stayMinutes", "60.5")]
    [TestCase("priority", "0")]
    [TestCase("priority", "6")]
    [TestCase("priority", "null")]
    [TestCase("requestedArrival", "\"tomorrow\"")]
    [TestCase("requestedArrival", "\"0001-01-01T00:00:00+14:00\"")]
    public async Task A_wrong_value_is_invalid(string field, string json)
    {
        var call = NewCall();
        call[field] = "REPLACED";
        using var body = JsonBody(call.ToJsonString().Replace("\"REPLACED\"", json, StringComparison.Ordinal));

        await ReadAsync(await Client.PostAsync(new Uri("/api/calls", UriKind.Relative), body), HttpStatusCode.BadRequest);

        Assert.That(await Api.CountAsync("ship_calls"), Is.Zero);
    }

    [TestCase("vesselName")]
    [TestCase("length")]
    [TestCase("draught")]
    [TestCase("needsShorePower")]
    [TestCase("requestedArrival")]
    [TestCase("stayMinutes")]
    public async Task A_missing_value_is_invalid(string field)
    {
        var call = NewCall();
        call.Remove(field);

        await ReadAsync(await Client.PostAsJsonAsync("/api/calls", call), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task A_name_has_at_most_100_characters()
    {
        await CreateAsync(NewCall(new string('æ', 100)));
        await ReadAsync(await Client.PostAsJsonAsync("/api/calls", NewCall(new string('a', 101))), HttpStatusCode.BadRequest);
    }

    [TestCase("2027-03-01T10:00:00Z", 180, "B", "2027-03-01T16:45:00Z")]
    [TestCase("2027-03-01T08:00:00Z", 540, "A", "2027-03-01T08:00:00Z")]
    public async Task The_suggestion_is_the_first_slot_that_fits(string requested, int stay, string berth, string arrival)
    {
        var call = await CreateAsync(NewCall(requested: requested, stay: stay, draught: 6.4));

        var slot = (await ReadAsync(await Client.GetAsync($"/api/calls/{call["id"]}/suggestion")))["slot"]!;

        Assert.That(((string)slot["berth"]!, (string)slot["arrival"]!), Is.EqualTo((berth, arrival)));
    }

    [Test]
    public async Task Without_a_slot_the_suggestion_is_null()
    {
        var call = await CreateAsync(NewCall(requested: "2027-03-01T10:00:00Z", stay: 300, draught: 6.4));

        var suggestion = (await ReadAsync(await Client.GetAsync($"/api/calls/{call["id"]}/suggestion"))).AsObject();

        Assert.That(suggestion.TryGetPropertyValue("slot", out var slot) && slot is null, Is.True);
    }

    [Test]
    public async Task A_cancelled_call_cannot_be_cancelled_or_planned()
    {
        var call = await CreateAsync(NewCall());
        var cancelled = await ReadAsync(await CancelAsync(call, 1));

        Assert.That(((string)cancelled["status"]!, (int)cancelled["revision"]!), Is.EqualTo(("Cancelled", 2)));
        await ReadAsync(await CancelAsync(call, 2), HttpStatusCode.Conflict);
        await ReadAsync(await PutPlanAsync(cancelled, "A", Morning), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task An_old_revision_does_not_cancel()
    {
        var call = await PlannedAsync("A", Morning, NewCall());

        await ReadAsync(await CancelAsync(call, 1), HttpStatusCode.Conflict);

        Assert.That((string)(await OnBoardAsync(call))["status"]!, Is.EqualTo("Planned"));
    }

    [Test]
    public async Task Every_change_writes_one_event_and_one_outbox_message()
    {
        var call = await PlannedAsync("A", Morning, NewCall());
        call = await ReadAsync(await PutPlanAsync(call, "C", Morning));
        await ReadAsync(
            await Client.PostAsJsonAsync("/api/closures", new JsonObject { ["from"] = "2027-03-01T07:30:00Z", ["to"] = "2027-03-01T07:40:00Z", ["reason"] = "Fog" }),
            HttpStatusCode.Created);
        call = await ReadAsync(await PutPlanAsync(await OnBoardAsync(call), "C", "2027-03-01T09:00:00Z"));
        await ReadAsync(await CancelAsync(call, 5));

        Assert.That(await HistoryAsync(call), Is.EqualTo(FullHistory));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(FullHistory.Length));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(FullHistory.Length));
    }

    private static StringContent JsonBody(string json) => new(json, System.Text.Encoding.UTF8, "application/json");

    private Task<HttpResponseMessage> CancelAsync(JsonNode call, int revision) =>
        Client.PostAsJsonAsync($"/api/calls/{call["id"]}/cancel", new JsonObject { ["expectedRevision"] = revision });
}

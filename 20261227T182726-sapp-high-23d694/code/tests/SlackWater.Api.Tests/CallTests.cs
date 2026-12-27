using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class CallTests : HarbourFixture
{
    [Test]
    public async Task A_new_call_waits_and_is_told_in_utc()
    {
        var call = await SendForAsync(
            HttpStatusCode.Created, HttpMethod.Post, "/api/calls", NewCall("Aurora", "2027-03-01T12:00:00+02:00", length: 80.5));

        call["id"]!.GetValue<Guid>();
        call.AsObject().Remove("id");
        Assert.That(call.ToJsonString(), Is.EqualTo(new JsonObject
        {
            ["vesselName"] = "Aurora",
            ["length"] = 80.5,
            ["draught"] = 2,
            ["needsShorePower"] = false,
            ["requestedArrival"] = "2027-03-01T10:00:00Z",
            ["stayMinutes"] = 180,
            ["priority"] = 1,
            ["status"] = "Waiting",
            ["plannedBerth"] = null,
            ["plannedArrival"] = null,
            ["revision"] = 1,
        }.ToJsonString()));
    }

    [TestCase("vesselName", "\"\"")]
    [TestCase("vesselName", "null")]
    [TestCase("vesselName", "\"a\\u0000b\"")]
    [TestCase("vesselName", "\"a\\ud800b\"")]
    [TestCase("length", "0")]
    [TestCase("length", "\"80\"")]
    [TestCase("length", "1e300")]
    [TestCase("draught", "-1")]
    [TestCase("needsShorePower", "null")]
    [TestCase("requestedArrival", "\"tomorrow\"")]
    [TestCase("requestedArrival", "5")]
    [TestCase("requestedArrival", "\"0001-01-01T00:00:00+05:00\"")]
    [TestCase("stayMinutes", "29")]
    [TestCase("stayMinutes", "20161")]
    [TestCase("stayMinutes", "30.5")]
    [TestCase("priority", "0")]
    [TestCase("priority", "6")]
    [TestCase("priority", "1.5")]
    public async Task A_value_outside_its_limits_is_refused(string property, string value)
    {
        using var content = new StringContent(WithValue(property, value), System.Text.Encoding.UTF8, "application/json");
        using var response = await Client.PostAsync(new Uri("/api/calls", UriKind.Relative), content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [TestCase("vesselName")]
    [TestCase("needsShorePower")]
    [TestCase("requestedArrival")]
    [TestCase("stayMinutes")]
    public async Task A_missing_value_is_refused(string property)
    {
        var call = NewCall();
        call.Remove(property);

        await SendForAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "/api/calls", call);
    }

    [Test]
    public async Task Values_at_their_limits_are_accepted()
    {
        await CreateCallAsync(NewCall(new string('x', 100), stayMinutes: 30));
        await CreateCallAsync(NewCall(stayMinutes: 20160));

        await SendForAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "/api/calls", NewCall(new string('x', 101)));
    }

    [Test]
    public async Task The_suggestion_is_the_first_valid_slot()
    {
        var id = await CreateCallAsync(NewCall(draught: 6.4));

        var suggestion = await GetAsync($"/api/calls/{id}/suggestion");

        Assert.That(suggestion.ToJsonString(), Is.EqualTo("""{"slot":{"berth":"B","arrival":"2027-03-01T16:45:00Z"}}"""));
    }

    [Test]
    public async Task Without_a_slot_the_suggestion_says_so()
    {
        var id = await CreateCallAsync(NewCall(draught: 6.4, stayMinutes: 300));

        Assert.That((await GetAsync($"/api/calls/{id}/suggestion")).ToJsonString(), Is.EqualTo("""{"slot":null}"""));
    }

    [Test]
    public async Task The_suggestion_goes_around_planned_calls()
    {
        await PlanAsync(await CreateCallAsync(), "B", "2027-03-01T10:00:00Z");
        var id = await CreateCallAsync();

        var slot = (await GetAsync($"/api/calls/{id}/suggestion"))["slot"]!;

        Assert.That((Text(slot, "berth"), Text(slot, "arrival")), Is.EqualTo(("A", "2027-03-01T11:00:00Z")));
    }

    [Test]
    public async Task History_tells_every_change_with_the_newest_first()
    {
        var id = await CreateCallAsync();
        await PlanAsync(id, "A", "2027-03-01T10:00:00Z");
        await PlanAsync(id, "B", "2027-03-01T10:00:00Z", 2);
        await CloseAsync("2027-03-01T09:00:00Z", "2027-03-01T10:00:00Z");
        await PlanAsync(id, "B", "2027-03-01T11:00:00Z", 4);
        await SendForAsync(HttpStatusCode.OK, HttpMethod.Post, $"/api/calls/{id}/cancel", new JsonObject { ["expectedRevision"] = 5 });

        var history = await GetAsync($"/api/calls/{id}/history");

        Assert.That(
            Texts(history, "kind"),
            Is.EqualTo(new[] { "Cancelled", "Replanned", "ClosureAffected", "Replanned", "Planned", "Created" }));
        Assert.That(Text(history[0]!, "at"), Is.EqualTo("2027-02-27T09:30:00Z"));
    }

    [Test]
    public async Task A_cancelled_call_accepts_no_change()
    {
        var id = await CreateCallAsync();
        var cancel = new JsonObject { ["expectedRevision"] = 1 };
        var cancelled = await SendForAsync(HttpStatusCode.OK, HttpMethod.Post, $"/api/calls/{id}/cancel", cancel);

        await SendForAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"/api/calls/{id}/cancel", new JsonObject { ["expectedRevision"] = 2 });
        await SendForAsync(HttpStatusCode.Conflict, HttpMethod.Put, $"/api/calls/{id}/plan", NewPlan("A", "2027-03-01T10:00:00Z", 2));

        Assert.That((Text(cancelled, "status"), await HistoryAsync(id)), Is.EqualTo(("Cancelled", new[] { "Cancelled", "Created" })));
    }

    [Test]
    public async Task Cancelling_needs_the_latest_revision()
    {
        var id = await CreateCallAsync();

        await SendForAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"/api/calls/{id}/cancel", new JsonObject { ["expectedRevision"] = 2 });

        Assert.That(await HistoryAsync(id), Is.EqualTo(new[] { "Created" }));
    }

    private static string WithValue(string property, string json)
    {
        var call = NewCall();
        call.Remove(property);
        return $"{call.ToJsonString()[..^1]},\"{property}\":{json}}}";
    }
}

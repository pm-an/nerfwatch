using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTest
{
    [Test]
    public async Task Created_call_waits_with_revision_1_and_utc_times()
    {
        var response = await Api.Client.PostAsJsonAsync("/api/calls", new
        {
            vesselName = "Meridian",
            length = 80.5,
            draught = 6.4,
            needsShorePower = true,
            requestedArrival = "2027-03-01T10:00:00+02:00",
            stayMinutes = 180,
        });

        var call = await SlackWaterApi.ReadAsync(response, HttpStatusCode.Created);
        var expected = JsonNode.Parse($$"""
            {
              "id": "{{call["id"]}}", "vesselName": "Meridian", "length": 80.5, "draught": 6.4, "needsShorePower": true,
              "requestedArrival": "2027-03-01T08:00:00Z", "stayMinutes": 180, "priority": 1, "status": "Waiting",
              "plannedBerth": null, "plannedArrival": null, "revision": 1
            }
            """);
        Assert.That(JsonNode.DeepEquals(call, expected), call.ToJsonString());
    }

    [Test]
    public async Task Suggestion_can_be_planned_and_is_written_to_the_history()
    {
        var call = await Api.CreateCallAsync("2027-03-01T10:00:00Z", 180, draught: 6.4m);
        var slot = (await Api.GetAsync($"/api/calls/{call["id"]}/suggestion"))["slot"]!;
        Assert.That(slot.ToJsonString(), Is.EqualTo("""{"berth":"B","arrival":"2027-03-01T16:45:00Z"}"""));

        var planned = await SlackWaterApi.ReadAsync(await Api.PlanAsync(call, "B", "2027-03-01T16:45:00Z"));

        Assert.That((string?)planned["status"], Is.EqualTo("Planned"));
        Assert.That((string?)planned["plannedArrival"], Is.EqualTo("2027-03-01T16:45:00Z"));
        Assert.That((int)planned["revision"]!, Is.EqualTo(2));
        var history = (await Api.GetAsync($"/api/calls/{call["id"]}/history")).AsArray();
        Assert.That(history.Select(entry => (string?)entry!["kind"]), Is.EqualTo(Texts("Planned", "Created")));
        Assert.That((string?)history[0]!["details"], Is.EqualTo("Berth B, 2027-03-01 16:45 UTC"));
        Assert.That((string?)history[0]!["at"], Is.EqualTo("2027-02-28T12:00:00Z"));
    }

    [Test]
    public async Task Suggestion_is_null_when_nothing_fits()
    {
        var call = await Api.CreateCallAsync("2027-03-01T10:00:00Z", 300, draught: 6.4m);
        Assert.That((await Api.GetAsync($"/api/calls/{call["id"]}/suggestion")).ToJsonString(), Is.EqualTo("""{"slot":null}"""));
    }

    [Test]
    public async Task Plan_that_breaks_rules_names_them_and_changes_nothing()
    {
        await Api.CreatePlannedCallAsync("A", "2027-03-01T08:00:00Z");
        var call = await Api.CreateCallAsync();

        var problem = await SlackWaterApi.ReadProblemAsync(await Api.PlanAsync(call, "A", "2027-03-01T08:00:00Z"), HttpStatusCode.UnprocessableEntity);

        Assert.That(problem["violations"]!.AsArray().Select(code => (string?)code), Is.EquivalentTo(Texts("berth.occupied", "channel.busy")));
        Assert.That((await Api.GetAsync($"/api/calls/{call["id"]}/history")).AsArray(), Has.Count.EqualTo(1));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(3));
    }

    [Test]
    public async Task Old_revision_and_cancelled_call_are_conflicts()
    {
        var call = await Api.CreatePlannedCallAsync("A", "2027-03-01T08:00:00Z");
        await SlackWaterApi.ReadProblemAsync(await Api.PlanAsync(call, "C", "2027-03-01T08:00:00Z", revision: 1), HttpStatusCode.Conflict);
        await SlackWaterApi.ReadProblemAsync(await CancelAsync(call, 1), HttpStatusCode.Conflict);

        var cancelled = await SlackWaterApi.ReadAsync(await CancelAsync(call, 2));

        Assert.That((string?)cancelled["status"], Is.EqualTo("Cancelled"));
        await SlackWaterApi.ReadProblemAsync(await CancelAsync(cancelled, 3), HttpStatusCode.Conflict);
        await SlackWaterApi.ReadProblemAsync(await Api.PlanAsync(cancelled, "A", "2027-03-01T08:00:00Z"), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Cancelled_call_frees_its_berth()
    {
        var first = await Api.CreatePlannedCallAsync("A", "2027-03-01T08:00:00Z");
        await SlackWaterApi.ReadAsync(await CancelAsync(first, 2));
        await Api.CreatePlannedCallAsync("A", "2027-03-01T08:00:00Z");
    }

    [Test]
    public async Task Input_is_checked_before_the_call_and_the_call_before_the_revision()
    {
        var unknown = JsonNode.Parse($$"""{ "id": "{{Guid.NewGuid()}}", "revision": 9 }""")!;
        await SlackWaterApi.ReadProblemAsync(await Api.PlanAsync(unknown, "X", "2027-03-01T08:00:00Z"), HttpStatusCode.BadRequest);
        await SlackWaterApi.ReadProblemAsync(await Api.PlanAsync(unknown, "A\0", "2027-03-01T08:00:00Z"), HttpStatusCode.BadRequest);
        await SlackWaterApi.ReadProblemAsync(await Api.PlanAsync(unknown, "A", "2027-03-01T08:00:00Z"), HttpStatusCode.NotFound);
        await SlackWaterApi.ReadProblemAsync(await Api.Client.GetAsync($"/api/calls/{unknown["id"]}/suggestion"), HttpStatusCode.NotFound);
        await SlackWaterApi.ReadProblemAsync(await Api.Client.GetAsync($"/api/calls/{unknown["id"]}/history"), HttpStatusCode.NotFound);

        var call = await Api.CreateCallAsync(length: 500);
        await SlackWaterApi.ReadProblemAsync(await Api.PlanAsync(call, "A", "2027-03-01T08:00:00Z", revision: 7), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Competing_plans_never_both_succeed()
    {
        var calls = new List<JsonNode>();
        for (var index = 0; index < 6; index++)
        {
            calls.Add(await Api.CreateCallAsync());
        }

        var answers = await Task.WhenAll(calls.Select((call, index) => Api.PlanAsync(call, index % 2 == 0 ? "A" : "C", "2027-03-01T08:00:00Z")));

        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(5));
    }

    private Task<HttpResponseMessage> CancelAsync(JsonNode call, int revision) =>
        Api.Client.PostAsJsonAsync($"/api/calls/{call["id"]}/cancel", new { expectedRevision = revision });
}

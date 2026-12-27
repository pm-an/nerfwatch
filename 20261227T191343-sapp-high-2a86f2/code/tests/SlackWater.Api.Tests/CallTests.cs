using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTest
{
    [Test]
    public async Task A_new_call_waits_with_the_first_revision_and_the_default_priority()
    {
        var request = Barge("2027-03-01T10:00:00+02:00");
        request.Remove("priority");
        var call = await CreateAsync(request);
        Assert.That(Text(call, "status"), Is.EqualTo("Waiting"));
        Assert.That(Text(call, "requestedArrival"), Is.EqualTo(Morning));
        Assert.That(call["priority"]!.GetValue<int>(), Is.EqualTo(1));
        Assert.That(call["revision"]!.GetValue<int>(), Is.EqualTo(1));
        Assert.That(call["plannedBerth"], Is.Null);
        Assert.That(call["plannedArrival"], Is.Null);
    }

    private static readonly TestCaseData[] InvalidValues =
    [
        new("vesselName", ""),
        new("vesselName", new string('x', 101)),
        new("vesselName", "a\0b"),
        new("vesselName", null),
        new("length", 0),
        new("length", "80"),
        new("draught", -0.1),
        new("needsShorePower", "yes"),
        new("requestedArrival", "1 March"),
        new("requestedArrival", 5),
        new("stayMinutes", 29),
        new("stayMinutes", 20161),
        new("stayMinutes", 30.5),
        new("priority", 0),
        new("priority", 6),
        new("priority", 1.5),
        new("priority", null),
    ];

    [TestCaseSource(nameof(InvalidValues))]
    public async Task Refuses_a_call_with_an_invalid_value(string property, object? value)
    {
        var request = Barge();
        request[property] = value is null ? null : JsonValue.Create(value);
        await ReadProblemAsync(await Client.PostAsJsonAsync("/api/calls", request), HttpStatusCode.BadRequest);
        Assert.That(await Api.CountAsync("ship_calls"), Is.Zero);
    }

    [TestCase("vesselName")]
    [TestCase("length")]
    [TestCase("needsShorePower")]
    [TestCase("requestedArrival")]
    [TestCase("stayMinutes")]
    public async Task Refuses_a_call_with_a_missing_value(string property)
    {
        var request = Barge();
        request.Remove(property);
        await ReadProblemAsync(await Client.PostAsJsonAsync("/api/calls", request), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Counts_the_characters_of_a_name_as_a_reader_does() =>
        await CreateAsync(Barge(name: string.Concat(Enumerable.Repeat("🚢", 100))));

    [Test]
    public async Task Suggests_the_slot_of_the_specification()
    {
        var call = await CreateAsync(Barge("2027-03-01T10:00:00Z", 180, 6.4m));
        var suggestion = await GetAsync($"/api/calls/{Text(call, "id")}/suggestion");
        Assert.That(suggestion.ToJsonString(), Is.EqualTo("""{"slot":{"berth":"B","arrival":"2027-03-01T16:45:00Z"}}"""));
    }

    [Test]
    public async Task Suggests_nothing_when_no_slot_fits()
    {
        var call = await CreateAsync(Barge("2027-03-01T10:00:00Z", 300, 6.4m));
        var suggestion = await GetAsync($"/api/calls/{Text(call, "id")}/suggestion");
        Assert.That(suggestion.ToJsonString(), Is.EqualTo("""{"slot":null}"""));
    }

    [Test]
    public async Task Cancelling_ends_a_call_and_frees_its_berth()
    {
        var planned = await PlanAsync(await CreateAsync(Barge()), "A", Morning);
        var cancelled = await ReadAsync(await TryCancelAsync(planned));
        Assert.That(Text(cancelled, "status"), Is.EqualTo("Cancelled"));
        Assert.That(cancelled["revision"]!.GetValue<int>(), Is.EqualTo(3));

        await PlanAsync(await CreateAsync(Barge()), "A", Morning);
        await ReadProblemAsync(await TryCancelAsync(cancelled), HttpStatusCode.Conflict);
        await ReadProblemAsync(await TryPlanAsync(cancelled, "C", Morning), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Cancelling_from_an_old_revision_is_a_conflict()
    {
        var call = await CreateAsync(Barge());
        await PlanAsync(call, "A", Morning);
        await ReadProblemAsync(await TryCancelAsync(call), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task History_lists_every_change_newest_first_with_one_outbox_message_each()
    {
        var call = await PlanAsync(await CreateAsync(Barge()), "A", Morning);
        await ReadAsync(await TryCloseAsync("2027-03-01T07:30:00Z", "2027-03-01T07:40:00Z"), HttpStatusCode.Created);
        call["revision"] = 3;
        await ReadAsync(await TryCancelAsync(await PlanAsync(call, "C", "2027-03-01T12:00:00Z")));

        var history = (await GetAsync($"/api/calls/{Text(call, "id")}/history")).AsArray();
        AssertList(history.Select(entry => Text(entry!, "kind")), "Cancelled", "Replanned", "ClosureAffected", "Planned", "Created");
        Assert.That(history.Select(entry => entry!["at"]!.GetValue<DateTimeOffset>()), Is.All.EqualTo(SlackWaterApi.Now));
        Assert.That(Text(history[3]!, "details"), Is.EqualTo("Berth A, 2027-03-01 08:00 UTC."));
        Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(5));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(5));
    }

    [Test]
    public async Task Unknown_calls_are_not_found()
    {
        var unknown = new JsonObject { ["id"] = Guid.NewGuid().ToString(), ["revision"] = 1 };
        var address = $"/api/calls/{Text(unknown, "id")}";
        await ReadProblemAsync(await Client.GetAsync($"{address}/suggestion"), HttpStatusCode.NotFound);
        await ReadProblemAsync(await Client.GetAsync($"{address}/history"), HttpStatusCode.NotFound);
        await ReadProblemAsync(await TryCancelAsync(unknown), HttpStatusCode.NotFound);
        await ReadProblemAsync(await TryPlanAsync(unknown, "A", Morning), HttpStatusCode.NotFound);
    }
}

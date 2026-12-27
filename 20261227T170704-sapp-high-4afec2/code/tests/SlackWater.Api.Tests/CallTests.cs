using static SlackWater.Api.Tests.HarbourApi;

namespace SlackWater.Api.Tests;

public sealed class CallTests : ApiTest
{
    [Test]
    public async Task New_call_waits_with_revision_1_and_answers_in_utc()
    {
        var call = await Api.CreateCallAsync(new { requestedArrival = "2027-03-01T12:00:00+02:00", length = 80.25 });
        Assert.Multiple(() =>
        {
            Assert.That(call["status"]!.GetValue<string>(), Is.EqualTo("Waiting"));
            Assert.That(call["revision"]!.GetValue<int>(), Is.EqualTo(1));
            Assert.That(call["priority"]!.GetValue<int>(), Is.EqualTo(1));
            Assert.That(call["length"]!.GetValue<decimal>(), Is.EqualTo(80.25m));
            Assert.That(call["requestedArrival"]!.GetValue<string>(), Is.EqualTo("2027-03-01T10:00:00Z"));
            Assert.That(call["plannedBerth"], Is.Null);
            Assert.That(call["plannedArrival"], Is.Null);
        });
    }

    [Test]
    public async Task Suggestion_can_be_planned()
    {
        var call = await Api.CreateCallAsync(new { draught = 6.4 });
        var slot = (await Api.GetAsync($"api/calls/{call["id"]}/suggestion"))["slot"]!;
        Assert.That(slot.ToJsonString(), Is.EqualTo("""{"berth":"B","arrival":"2027-03-01T16:45:00Z"}"""));

        var planned = await ReadAsync(await Api.PlanAsync(call, "B", "2027-03-01T17:45:00+01:00"));
        Assert.Multiple(() =>
        {
            Assert.That(planned["status"]!.GetValue<string>(), Is.EqualTo("Planned"));
            Assert.That(planned["plannedBerth"]!.GetValue<string>(), Is.EqualTo("B"));
            Assert.That(planned["plannedArrival"]!.GetValue<string>(), Is.EqualTo("2027-03-01T16:45:00Z"));
            Assert.That(planned["revision"]!.GetValue<int>(), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task Suggestion_leaves_room_for_planned_ships_but_not_for_the_ship_itself()
    {
        var planned = await Api.CreatePlannedAsync("B", "2027-03-01T10:00:00Z");
        var other = await Api.CreateCallAsync();
        var own = await Api.GetAsync($"api/calls/{planned["id"]}/suggestion");
        var next = await Api.GetAsync($"api/calls/{other["id"]}/suggestion");
        Assert.Multiple(() =>
        {
            Assert.That(own["slot"]!["arrival"]!.GetValue<string>(), Is.EqualTo("2027-03-01T10:00:00Z"));
            Assert.That(next["slot"]!.ToJsonString(), Is.EqualTo("""{"berth":"A","arrival":"2027-03-01T11:00:00Z"}"""));
        });
    }

    [Test]
    public async Task Suggestion_is_null_when_nothing_fits()
    {
        var call = await Api.CreateCallAsync(new { draught = 6.4, stayMinutes = 300 });
        Assert.That((await Api.GetAsync($"api/calls/{call["id"]}/suggestion"))["slot"], Is.Null);
    }

    [Test]
    public async Task Plan_that_breaks_rules_names_all_of_them_and_changes_nothing()
    {
        await Api.CreatePlannedAsync("B", "2027-03-01T10:00:00Z");
        var call = await Api.CreateCallAsync(new { needsShorePower = true });
        var answer = await Api.PlanAsync(call, "B", "2027-03-01T10:30:00Z");
        await AssertProblemAsync(answer, HttpStatusCode.UnprocessableEntity);
        Assert.Multiple(async () =>
        {
            Assert.That(await ViolationsAsync(answer), Is.EqualTo("berth.occupied, berth.power, channel.busy"));
            Assert.That(await Api.HistoryAsync(call), Is.EqualTo("Created"));
        });
    }

    [Test]
    public async Task Checks_come_in_the_order_400_404_409_422()
    {
        var call = await Api.CreateCallAsync(new { length = 1000 });
        var unknown = JsonNode.Parse($$"""{"id":"{{Guid.NewGuid()}}","revision":1}""")!;
        await AssertProblemAsync(await Api.PlanAsync(unknown, "Z", "2027-03-01T10:00:00Z"), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await Api.PlanAsync(unknown, "A", "2027-03-01T10:00:00Z"), HttpStatusCode.NotFound);
        await AssertProblemAsync(await Api.PlanAsync(call, "A", "2027-03-01T10:00:00Z", revision: 7), HttpStatusCode.Conflict);
        await AssertProblemAsync(await Api.PlanAsync(call, "A", "2027-03-01T10:00:00Z"), HttpStatusCode.UnprocessableEntity);
    }

    [Test]
    public async Task Cancelled_call_can_no_longer_be_changed_and_frees_its_berth()
    {
        var call = await Api.CreatePlannedAsync("B", "2027-03-01T10:00:00Z");
        await AssertProblemAsync(await CancelAsync(call, 1), HttpStatusCode.Conflict);

        var cancelled = await ReadAsync(await CancelAsync(call, 2));
        Assert.That(cancelled["status"]!.GetValue<string>(), Is.EqualTo("Cancelled"));
        await AssertProblemAsync(await CancelAsync(cancelled, 3), HttpStatusCode.Conflict);
        await AssertProblemAsync(await Api.PlanAsync(cancelled, "B", "2027-03-01T10:00:00Z"), HttpStatusCode.Conflict);
        await Api.CreatePlannedAsync("B", "2027-03-01T10:00:00Z");
    }

    [Test]
    public async Task History_lists_every_change_newest_first_with_one_outbox_message_each()
    {
        var call = await Api.CreatePlannedAsync("B", "2027-03-01T10:00:00Z");
        await Api.CloseAsync("2027-03-01T09:00:00Z", "2027-03-01T09:30:00Z");
        await Api.PlanAsync(call, "B", "2027-03-01T11:00:00Z", revision: 3);
        await CancelAsync(call, 4);
        Assert.Multiple(async () =>
        {
            Assert.That(
                await Api.HistoryAsync(call), Is.EqualTo("Cancelled, Replanned, ClosureAffected, Planned, Created"));
            Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(5));
            Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(5));
        });
    }

    [Test]
    public async Task Requests_that_compete_for_one_place_do_not_both_succeed()
    {
        var calls = new List<JsonNode>();
        for (var index = 0; index < 8; index++)
        {
            calls.Add(await Api.CreateCallAsync());
        }

        var answers = await Task.WhenAll(calls.Select((call, index) =>
            Api.PlanAsync(call, index % 2 == 0 ? "A" : "B", "2027-03-01T10:00:00Z")));
        Assert.Multiple(() =>
        {
            Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
            Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(7));
        });
    }

    [Test]
    public async Task Requests_that_change_one_call_at_once_do_not_overwrite_each_other()
    {
        var call = await Api.CreateCallAsync();
        var answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(index =>
            index % 2 == 0 ? CancelAsync(call, 1) : Api.PlanAsync(call, "A", "2027-03-01T10:00:00Z")));
        Assert.Multiple(async () =>
        {
            Assert.That(answers.Count(answer => answer.IsSuccessStatusCode), Is.EqualTo(1));
            Assert.That(answers.Count(answer => answer.StatusCode == HttpStatusCode.Conflict), Is.EqualTo(5));
            Assert.That(await Api.CountAsync("call_events"), Is.EqualTo(2));
        });
    }

    private Task<HttpResponseMessage> CancelAsync(JsonNode call, int expectedRevision) =>
        Api.Client.PostAsJsonAsync($"api/calls/{call["id"]}/cancel", new { expectedRevision });
}

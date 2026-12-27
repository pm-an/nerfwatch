using static SlackWater.Api.Tests.HarbourApi;

namespace SlackWater.Api.Tests;

public sealed class BoardTests : ApiTest
{
    [Test]
    public async Task Empty_database_gets_the_seed_once()
    {
        await Api.RestartAsync();
        var board = await Api.GetBoardAsync("2027-02-25T00:00:00Z", "2027-03-10T00:00:00Z");
        Assert.Multiple(() =>
        {
            Assert.That(
                board["berths"]!.AsArray().Select(berth => berth!.ToJsonString()),
                Does.Contain("""{"code":"B","length":90,"depth":5.0,"hasShorePower":false}""").And.Exactly(3).Items);
            Assert.That(board["tides"]!.AsArray(), Has.Count.EqualTo(13));
            Assert.That(board["rules"]!.ToJsonString(), Is.EqualTo(
                """[{"validFrom":"2027-01-01T00:00:00Z","channelDepth":5.0,"underKeelClearance":1.0,"berthClearance":0.3,"turnaroundMinutes":30,"transitMinutes":60}]"""));
            Assert.That(board["calls"]!.AsArray(), Is.Empty);
        });
    }

    [Test]
    public async Task Tides_are_those_in_the_period_and_the_nearest_on_each_side()
    {
        var board = await Api.GetBoardAsync("2027-03-01T12:45:00Z", "2027-03-02T01:05:00Z");
        Assert.That(
            Listed(board["tides"], "at"),
            Is.EqualTo("2027-03-01T06:30:00Z, 2027-03-01T12:45:00Z, 2027-03-01T18:55:00Z, 2027-03-02T01:05:00Z"));
    }

    // The visit of the planned ship is from 09:00, when it enters the channel, to 14:00, when it has left it.
    [TestCase("2027-03-01T14:00:00Z", "2027-03-02T00:00:00Z", false)]
    [TestCase("2027-03-01T13:59:00Z", "2027-03-02T00:00:00Z", true)]
    [TestCase("2027-03-01T00:00:00Z", "2027-03-01T09:00:00Z", false)]
    [TestCase("2027-03-01T00:00:00Z", "2027-03-01T09:01:00Z", true)]
    public async Task Planned_calls_are_on_the_board_while_their_visit_lasts(string from, string to, bool isShown)
    {
        var planned = await Api.CreatePlannedAsync("B", "2027-03-01T10:00:00Z");
        var waiting = await Api.CreateCallAsync(new { requestedArrival = "2030-01-01T00:00:00Z" });
        var ids = (await Api.GetBoardAsync(from, to))["calls"]!.AsArray().Select(call => call!["id"]!.GetValue<string>()).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(ids.Contains(planned["id"]!.GetValue<string>()), Is.EqualTo(isShown));
            Assert.That(ids, Does.Contain(waiting["id"]!.GetValue<string>()));
        });
    }

    [Test]
    public async Task Transit_on_the_board_follows_the_rules_at_the_arrival()
    {
        await Api.ExecuteAsync("INSERT INTO harbour_rules SELECT '2027-03-01 09:30Z', channel_depth, under_keel_clearance, berth_clearance, turnaround, '2 hours' FROM harbour_rules");
        await Api.CreatePlannedAsync("B", "2027-03-01T10:00:00Z");
        var board = await Api.GetBoardAsync("2027-03-01T14:30:00Z", "2027-03-02T00:00:00Z");
        Assert.Multiple(() =>
        {
            Assert.That(board["calls"]!.AsArray(), Has.Count.EqualTo(1));
            Assert.That(board["rules"]!.AsArray(), Has.Count.EqualTo(2));
        });
    }

    [Test]
    public async Task Cancelled_calls_are_not_on_the_board()
    {
        var call = await Api.CreateCallAsync();
        await Api.Client.PostAsJsonAsync($"api/calls/{call["id"]}/cancel", new { expectedRevision = 1 });
        Assert.That((await Api.GetBoardAsync())["calls"]!.AsArray(), Is.Empty);
    }

    [Test]
    public async Task Closure_asks_for_a_new_plan_only_from_ships_in_the_channel()
    {
        var entering = await Api.CreatePlannedAsync("B", "2027-03-01T10:00:00Z");
        var alongside = await Api.CreatePlannedAsync("A", "2027-03-01T08:00:00Z", new { stayMinutes = 600 });
        var answer = await Api.CloseAsync("2027-03-01T09:30:00Z", "2027-03-01T09:45:00Z");
        Assert.That(answer.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var affected = (await ReadAsync(answer))["affectedCalls"]!.AsArray();
        Assert.Multiple(async () =>
        {
            Assert.That(affected, Has.Count.EqualTo(1));
            Assert.That(affected[0]!["id"]!.GetValue<string>(), Is.EqualTo(entering["id"]!.GetValue<string>()));
            Assert.That(affected[0]!["status"]!.GetValue<string>(), Is.EqualTo("NeedsReplan"));
            Assert.That(affected[0]!["plannedBerth"]!.GetValue<string>(), Is.EqualTo("B"));
            Assert.That(await Api.HistoryAsync(alongside), Is.EqualTo("Planned, Created"));
        });

        await Api.CreatePlannedAsync("B", "2027-03-01T11:00:00Z");
        Assert.That((await Api.GetBoardAsync())["closures"]!.AsArray().Single()!["reason"]!.GetValue<string>(), Is.EqualTo("Fog"));
        Assert.That((await Api.GetBoardAsync("2027-03-01T09:45:00Z"))["closures"]!.AsArray(), Is.Empty);
    }

    [Test]
    public async Task Extreme_calls_and_closures_do_not_stop_the_others()
    {
        await Api.CreateCallAsync(new { length = decimal.MaxValue, draught = decimal.MaxValue });
        await Api.CreateCallAsync(new { requestedArrival = "0001-01-01T00:00:00Z", stayMinutes = 20160 });
        var last = await Api.CreateCallAsync(new { requestedArrival = "9999-12-31T23:59:59.9999999Z", stayMinutes = 20160 });
        var normal = await Api.CreateCallAsync();
        await Api.CloseAsync("0001-01-01T00:00:00Z", "2027-03-01T09:30:00Z", "Before");
        await Api.CloseAsync("2027-03-02T00:00:00Z", "9999-12-31T23:59:59.9999999Z", "After");

        var board = await Api.GetBoardAsync();
        var suggestion = await Api.GetAsync($"api/calls/{normal["id"]}/suggestion");
        var none = await Api.GetAsync($"api/calls/{last["id"]}/suggestion");
        var plan = await Api.GetAsync("api/day-plan");
        Assert.Multiple(() =>
        {
            Assert.That(board["calls"]!.AsArray(), Has.Count.EqualTo(4));
            Assert.That(board["closures"]!.AsArray(), Has.Count.EqualTo(2));
            Assert.That(suggestion["slot"]!["arrival"]!.GetValue<string>(), Is.EqualTo("2027-03-01T10:30:00Z"));
            Assert.That(none["slot"], Is.Null);
            Assert.That(plan["stays"]!.AsArray().Single()!["callId"]!.GetValue<string>(), Is.EqualTo(normal["id"]!.GetValue<string>()));
            Assert.That(plan["leftOut"]!.AsArray(), Has.Count.EqualTo(3));
        });
    }
}

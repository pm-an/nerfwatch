using System.Text.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class BoardTests : ApiFixture
{
    [Test]
    public async Task A_new_harbour_has_the_seed()
    {
        var board = await Api.GetBoardAsync("2027-02-20T00:00:00Z", "2027-03-10T00:00:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(board.GetProperty("berths").Texts("code"), Is.EqualTo((string[])["A", "B", "C"]));
            Assert.That(board.GetProperty("tides").GetArrayLength(), Is.EqualTo(13));
            Assert.That(board.GetProperty("calls").GetArrayLength(), Is.Zero);
            var rules = board.GetProperty("rules")[0];
            Assert.That(rules.Text("validFrom"), Is.EqualTo("2027-01-01T00:00:00Z"));
            Assert.That(rules.GetProperty("channelDepth").GetDouble(), Is.EqualTo(5.0));
            Assert.That(rules.GetProperty("turnaroundMinutes").GetInt32(), Is.EqualTo(30));
            Assert.That(rules.GetProperty("transitMinutes").GetInt32(), Is.EqualTo(60));
        });
    }

    [Test]
    public async Task Tide_points_reach_one_beyond_each_side_of_the_period()
    {
        var board = await Api.GetBoardAsync("2027-03-01T12:00:00Z", "2027-03-01T19:00:00Z");

        Assert.That(board.GetProperty("tides").Texts("at"), Is.EqualTo((string[])["2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z", "2027-03-02T01:05:00Z"]));
    }

    [TestCase("2027-03-01T12:00:00Z", "2027-03-01T13:00:00Z", false)]
    [TestCase("2027-03-01T11:59:00Z", "2027-03-01T13:00:00Z", true)]
    [TestCase("2027-03-01T05:00:00Z", "2027-03-01T07:00:00Z", false)]
    [TestCase("2027-03-01T05:00:00Z", "2027-03-01T07:01:00Z", true)]
    public async Task A_planned_call_is_shown_while_its_visit_with_transits_overlaps(string from, string to, bool shown)
    {
        await (await Api.PlanAsync(await Api.CreateCallAsync(), "B", "2027-03-01T08:00:00Z")).ReadAsync(200);

        var board = await Api.GetBoardAsync(from, to);

        Assert.That(board.GetProperty("calls").GetArrayLength(), Is.EqualTo(shown ? 1 : 0));
    }

    [Test]
    public async Task Waiting_calls_are_shown_in_every_period()
    {
        await Api.CreateCallAsync(arrival: "2031-01-01T00:00:00Z");

        Assert.That((await Api.GetBoardAsync()).GetProperty("calls").GetArrayLength(), Is.EqualTo(1));
    }

    [Test]
    public async Task Closures_are_shown_while_they_overlap_the_period()
    {
        await (await Api.CloseAsync("2027-03-01T10:00:00Z", "2027-03-01T12:00:00Z", "Dredging")).ReadAsync(201);

        var inside = await Api.GetBoardAsync("2027-03-01T11:00:00Z", "2027-03-01T13:00:00Z");
        var after = await Api.GetBoardAsync("2027-03-01T12:00:00Z", "2027-03-01T13:00:00Z");

        Assert.That(inside.GetProperty("closures").Texts("reason"), Is.EqualTo((string[])["Dredging"]));
        Assert.That(after.GetProperty("closures").GetArrayLength(), Is.Zero);
    }

    [Test]
    public async Task A_closure_moves_only_calls_whose_transit_it_overlaps()
    {
        var moving = await (await Api.PlanAsync(await Api.CreateCallAsync("Aurora"), "B", "2027-03-01T08:00:00Z")).ReadAsync(200);
        await (await Api.PlanAsync(await Api.CreateCallAsync("Borealis", stay: 600), "C", "2027-03-01T10:00:00Z")).ReadAsync(200);

        var answer = await (await Api.CloseAsync("2027-03-01T11:30:00Z", "2027-03-01T13:00:00Z")).ReadAsync(201);

        var affected = answer.GetProperty("affectedCalls");
        Assert.Multiple(() =>
        {
            Assert.That(answer.GetProperty("closure").Text("reason"), Is.EqualTo("Dredging"));
            Assert.That(affected.Texts("id"), Is.EqualTo(new[] { moving.Id() }));
            Assert.That(affected[0].Text("status"), Is.EqualTo("NeedsReplan"));
            Assert.That(affected[0].Text("plannedBerth"), Is.EqualTo("B"));
            Assert.That(affected[0].GetProperty("revision").GetInt32(), Is.EqualTo(3));
        });
    }

    [Test]
    public async Task A_call_that_lost_its_place_no_longer_blocks_others()
    {
        await (await Api.PlanAsync(await Api.CreateCallAsync(), "B", "2027-03-01T08:00:00Z")).ReadAsync(200);
        await (await Api.CloseAsync("2027-03-01T06:00:00Z", "2027-03-01T07:10:00Z")).ReadAsync(201);

        var other = await Api.CreateCallAsync("Borealis");

        await (await Api.PlanAsync(other, "B", "2027-03-01T08:10:00Z")).ReadAsync(200);
    }

    [Test]
    public async Task A_later_version_of_the_rules_counts_from_its_start()
    {
        await Api.ExecuteAsync("""
            INSERT INTO harbour_rules (valid_from, channel_depth, under_keel_clearance, berth_clearance, turnaround, transit)
            VALUES ('2027-03-02 00:00Z', 5.0, 1.0, 0.3, '30 minutes', '2 hours')
            """);
        try
        {
            await (await Api.PlanAsync(await Api.CreateCallAsync(), "B", "2027-03-02T08:00:00Z")).ReadAsync(200);

            var board = await Api.GetBoardAsync("2027-03-02T12:30:00Z", "2027-03-02T14:00:00Z");

            Assert.That(board.GetProperty("calls").GetArrayLength(), Is.EqualTo(1));
            Assert.That(board.GetProperty("rules").GetArrayLength(), Is.EqualTo(2));
        }
        finally
        {
            await Api.ExecuteAsync("DELETE FROM harbour_rules WHERE valid_from > '2027-03-01 00:00Z'");
        }
    }
}

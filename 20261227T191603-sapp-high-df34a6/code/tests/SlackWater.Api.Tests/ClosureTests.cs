using System.Net;

namespace SlackWater.Api.Tests;

public sealed class ClosureTests : ApiTest
{
    [Test]
    public async Task A_closure_moves_the_planned_calls_whose_transit_it_overlaps()
    {
        var hit = await PlanAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");
        var missed = await PlanAsync(await CreateCallAsync(("stayMinutes", 60)), "A", "2027-03-01T17:45:00Z");
        var waiting = await CreateCallAsync();

        var answer = await (await TryCloseAsync("2027-03-01T20:00:00Z", "2027-03-01T21:00:00Z")).ReadAsync(HttpStatusCode.Created);

        var affected = answer.Items("affectedCalls").Single();
        Assert.Multiple(() =>
        {
            Assert.That(answer["closure"]!.AsObject().Text("from"), Is.EqualTo("2027-03-01T20:00:00Z"));
            Assert.That(affected.Text("id"), Is.EqualTo(hit.Text("id")));
            Assert.That(affected.Text("status"), Is.EqualTo("NeedsReplan"));
            Assert.That(affected.Text("plannedBerth"), Is.EqualTo("B"));
            Assert.That(affected.Text("plannedArrival"), Is.EqualTo("2027-03-01T16:45:00Z"));
            Assert.That(affected.Number("revision"), Is.EqualTo(3));
        });
        Assert.That(await HistoryOfAsync(hit), Is.EqualTo(["ClosureAffected", "Planned", "Created"]));
        Assert.That(await HistoryOfAsync(missed), Is.EqualTo(["Planned", "Created"]));
        Assert.That(await HistoryOfAsync(waiting), Is.EqualTo(["Created"]));
        Assert.That(await Server.CountAsync("outbox_messages"), Is.EqualTo(await Server.CountAsync("call_events")));
    }

    [Test]
    public async Task A_closure_during_the_stay_alone_affects_nothing()
    {
        await PlanAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");

        var answer = await (await TryCloseAsync("2027-03-01T16:45:00Z", "2027-03-01T19:45:00Z")).ReadAsync(HttpStatusCode.Created);

        Assert.That(answer.Items("affectedCalls"), Is.Empty);
    }

    [Test]
    public async Task An_affected_call_blocks_nobody_and_can_be_planned_again()
    {
        var affected = await PlanAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z");
        await TryCloseAsync("2027-03-01T20:40:00Z", "2027-03-01T21:00:00Z");
        await PlanAsync(await CreateCallAsync(("stayMinutes", 60)), "B", "2027-03-01T16:45:00Z");

        await PlanAsync(await FindOnBoardAsync(affected), "B", "2027-03-02T06:00:00Z");

        Assert.That(await HistoryOfAsync(affected), Is.EqualTo(["Replanned", "ClosureAffected", "Planned", "Created"]));
    }

    [Test]
    public async Task No_ship_passes_a_closed_harbour()
    {
        await TryCloseAsync("2027-03-01T16:00:00Z", "2027-03-01T16:10:00Z");

        var problem = await (await TryPlanAsync(await CreateCallAsync(), "B", "2027-03-01T16:45:00Z"))
            .ReadProblemAsync(HttpStatusCode.UnprocessableEntity);

        Assert.That(problem.Texts("violations"), Is.EqualTo(["harbour.closed"]));
    }

    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T10:00:00Z", "Dredging")]
    [TestCase("2027-03-01T11:00:00Z", "2027-03-01T10:00:00Z", "Dredging")]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T11:00:00Z", "")]
    public async Task Invalid_input_is_refused(string from, string to, string reason)
    {
        await (await TryCloseAsync(from, to, reason)).ReadProblemAsync(HttpStatusCode.BadRequest);
        Assert.That(await Server.CountAsync("closures"), Is.Zero);
    }

    [Test]
    public async Task A_reason_has_at_most_200_characters()
    {
        const string from = "2027-03-01T10:00:00Z", to = "2027-03-01T11:00:00Z";

        await (await TryCloseAsync(from, to, new string('x', 200))).ReadAsync(HttpStatusCode.Created);
        await (await TryCloseAsync(from, to, new string('x', 201))).ReadProblemAsync(HttpStatusCode.BadRequest);
    }
}

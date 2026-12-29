using System.Net;
using static SlackWater.Api.Tests.HarbourApi;
using static SlackWater.Api.Tests.Lists;

namespace SlackWater.Api.Tests;

public sealed class ClosureTests : ApiTest
{
    [Test]
    public async Task A_closure_takes_the_slot_of_every_ship_it_stops_in_the_channel()
    {
        var arriving = await Api.PlannedCallAsync("Alba", "A", "2027-03-01T08:00:00Z");
        await Api.PlannedCallAsync("Brita", "B", "2027-03-01T06:00:00Z", stayMinutes: 600);

        var answer = await ReadAsync(await Api.CloseAsync("2027-03-01T07:30:00+00:00", "2027-03-01T08:00:00Z"), HttpStatusCode.Created);

        var affected = answer.GetProperty("affectedCalls").EnumerateArray().Single();
        Assert.Multiple(() =>
        {
            Assert.That(answer.GetProperty("closure").Text("from"), Is.EqualTo("2027-03-01T07:30:00Z"));
            Assert.That(affected.Id(), Is.EqualTo(arriving.Id()));
            Assert.That(affected.Text("status"), Is.EqualTo("NeedsReplan"));
            Assert.That(affected.Text("plannedBerth"), Is.EqualTo("A"));
            Assert.That(affected.Text("plannedArrival"), Is.EqualTo("2027-03-01T08:00:00Z"));
            Assert.That(affected.Number("revision"), Is.EqualTo(3));
        });
    }

    [Test]
    public async Task A_ship_that_lost_its_slot_blocks_nobody_and_the_closure_stops_new_plans()
    {
        await Api.PlannedCallAsync("Alba", "A", "2027-03-01T08:00:00Z");
        await ReadAsync(await Api.CloseAsync("2027-03-01T07:00:00Z", "2027-03-01T07:30:00Z"), HttpStatusCode.Created);
        var other = await Api.CreateCallAsync(Ship("Brita"));

        var refused = await ReadProblemAsync(await Api.PlanAsync(other.Id(), "A", "2027-03-01T08:15:00Z", 1), HttpStatusCode.UnprocessableEntity);
        await ReadAsync(await Api.PlanAsync(other.Id(), "A", "2027-03-01T08:30:00Z", 1));

        Assert.That(refused.Texts("violations"), InOrder("harbour.closed"));
    }

    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T08:00:00Z", "Dredging")]
    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T07:00:00Z", "Dredging")]
    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T09:00:00Z", "")]
    [TestCase("2027-03-01T08:00:00Z", "2027-03-01T09:00:00Z", "\0")]
    [TestCase("soon", "2027-03-01T09:00:00Z", "Dredging")]
    public async Task Invalid_input_is_refused(string from, string to, string reason)
    {
        await ReadProblemAsync(await Api.CloseAsync(from, to, reason), HttpStatusCode.BadRequest);
        Assert.That(await Api.CountAsync("closures"), Is.Zero);
    }

    [Test]
    public async Task A_reason_has_at_most_200_characters()
    {
        await ReadProblemAsync(await Api.CloseAsync("2027-04-01", "2027-04-02", new string('x', 201)), HttpStatusCode.BadRequest);
        await ReadAsync(await Api.CloseAsync("2027-04-01", "2027-04-02", new string('x', 200)), HttpStatusCode.Created);
    }
}

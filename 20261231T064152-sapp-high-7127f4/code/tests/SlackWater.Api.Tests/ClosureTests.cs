using System.Net;

namespace SlackWater.Api.Tests;

public sealed class ClosureTests : ApiTest
{
    [Test]
    public async Task A_closure_takes_the_plan_of_ships_in_the_channel_and_frees_their_place()
    {
        var hit = await PlannedAsync(Ship("Hit"), "B", "2027-03-01T16:45:00Z");
        await PlannedAsync(Ship("Alongside", draught: 2, stayMinutes: 600), "C", "2027-03-01T12:00:00Z");

        var answer = await ReadAsync(
            await CloseAsync("2027-03-01T17:00:00+01:00", "2027-03-01T16:30:00Z", "Dredging"),
            HttpStatusCode.Created);

        var closure = answer["closure"]!;
        var affected = answer["affectedCalls"]!.AsArray().Single()!;
        Assert.Multiple(() =>
        {
            Assert.That((string?)closure["from"], Is.EqualTo("2027-03-01T16:00:00Z"));
            Assert.That((string?)closure["reason"], Is.EqualTo("Dredging"));
            Assert.That((string?)affected["id"], Is.EqualTo((string?)hit["id"]));
            Assert.That((string?)affected["status"], Is.EqualTo("NeedsReplan"));
            Assert.That((string?)affected["plannedBerth"], Is.EqualTo("B"));
            Assert.That((string?)affected["plannedArrival"], Is.EqualTo("2027-03-01T16:45:00Z"));
            Assert.That((int?)affected["revision"], Is.EqualTo(3));
        });
        await PlannedAsync(Ship("Next", stayMinutes: 60), "B", "2027-03-01T17:45:00Z");
        await AssertRecordedChangesAsync(7);
    }

    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T10:00:00Z", "Dredging")]
    [TestCase("2027-03-01T11:00:00Z", "2027-03-01T10:00:00Z", "Dredging")]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T11:00:00Z", "")]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T11:00:00Z", "a\0b")]
    [TestCase("now", "2027-03-01T11:00:00Z", "Dredging")]
    public async Task Wrong_input_is_refused(string from, string to, string reason) =>
        await AssertProblemAsync(await CloseAsync(from, to, reason), HttpStatusCode.BadRequest);

    [TestCase(200, HttpStatusCode.Created)]
    [TestCase(201, HttpStatusCode.BadRequest)]
    public async Task A_reason_has_at_most_two_hundred_characters(int length, HttpStatusCode expected) =>
        await ReadAsync(await CloseAsync("2027-03-01T10:00:00Z", "2027-03-01T11:00:00Z", new string('x', length)), expected);

    [Test]
    public async Task A_closure_of_all_time_leaves_the_harbour_working()
    {
        var call = await CreateAsync(Ship());
        await ReadAsync(await CloseAsync("0001-01-01T00:00:00Z", "9999-12-31T23:59:59.9999999Z"), HttpStatusCode.Created);

        Assert.Multiple(async () =>
        {
            Assert.That((await GetAsync(BoardPeriod))["closures"]!.AsArray(), Has.Count.EqualTo(1));
            Assert.That((await GetAsync($"/api/calls/{call["id"]}/suggestion"))["slot"], Is.Null);
            Assert.That((int?)(await GetAsync("/api/day-plan"))["cost"], Is.EqualTo(4320));
        });
    }
}

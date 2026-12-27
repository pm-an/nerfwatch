using System.Net;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public sealed class BoardTests : ApiTest
{
    [Test]
    public async Task An_empty_database_starts_with_the_seeded_harbour()
    {
        var board = await GetAsync(Board);

        Assert.That(Texts(board["berths"]!, "code"), Is.EqualTo((string[])["A", "B", "C"]));
        Assert.That(board["rules"]![0]!["transitMinutes"]!.GetValue<int>(), Is.EqualTo(60));
        Assert.That(board["calls"]!.AsArray(), Is.Empty);
    }

    [Test]
    public async Task Tides_cover_the_period_and_one_point_on_each_side()
    {
        var board = await GetAsync("/api/board?from=2027-03-01T07:00:00Z&to=2027-03-01T13:00:00Z");

        Assert.That(
            Texts(board["tides"]!, "at"),
            Is.EqualTo((string[])["2027-03-01T06:30:00Z", "2027-03-01T12:45:00Z", "2027-03-01T18:55:00Z"]));
    }

    // The visit runs from 05:00 to 10:00, transits included; the period includes its start and not its end.
    [TestCase("2027-03-01T09:59:00Z", "2027-03-01T12:00:00Z", true)]
    [TestCase("2027-03-01T10:00:00Z", "2027-03-01T12:00:00Z", false)]
    [TestCase("2027-03-01T00:00:00Z", "2027-03-01T05:01:00Z", true)]
    [TestCase("2027-03-01T00:00:00Z", "2027-03-01T05:00:00Z", false)]
    public async Task A_planned_call_shows_when_its_visit_overlaps_the_period(string from, string to, bool shown)
    {
        await PlannedAsync(await CreateAsync(), "C", "2027-03-01T06:00:00Z");

        var board = await GetAsync($"/api/board?from={from}&to={to}");

        Assert.That(board["calls"]!.AsArray(), Has.Count.EqualTo(shown ? 1 : 0));
    }

    [TestCase("/api/board")]
    [TestCase("/api/board?from=2027-03-02T00:00:00Z&to=2027-03-01T00:00:00Z")]
    [TestCase("/api/board?from=2027-03-01T00:00:00Z&to=2027-04-02T00:00:00Z")]
    [TestCase("/api/board?from=yesterday&to=2027-03-01T00:00:00Z")]
    public async Task A_bad_period_is_a_400(string path) =>
        await ReadAsync(await Client.GetAsync(path), HttpStatusCode.BadRequest);
}

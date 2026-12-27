using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public class CallTests : ApiTest
{
    [Test]
    public async Task ANewCallWaitsAndAnswersInUtc()
    {
        var response = await SendJsonAsync(HttpMethod.Post, "/api/calls", """
            {"vesselName":"Skua","length":80,"draught":6.4,"needsShorePower":false,
             "requestedArrival":"2027-03-01T12:00:00+02:00","stayMinutes":180}
            """);

        var call = await ReadAsync(response, HttpStatusCode.Created);

        using var scope = Assert.EnterMultipleScope();
        Assert.That(Text(call, "requestedArrival"), Is.EqualTo("2027-03-01T10:00:00Z"));
        Assert.That(Text(call, "status"), Is.EqualTo("Waiting"));
        Assert.That(call.GetProperty("priority").GetInt32(), Is.EqualTo(1));
        Assert.That(call.GetProperty("revision").GetInt32(), Is.EqualTo(1));
        Assert.That(call.GetProperty("plannedBerth").ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Null));
    }

    [Test]
    public async Task SuggestsTheWorkedExample()
    {
        var call = await CreateAsync(Ship(At(1, 10), draught: 6.4));

        var slot = (await GetAsync($"/api/calls/{Id(call)}/suggestion")).GetProperty("slot");

        Assert.That((Text(slot, "berth"), Text(slot, "arrival")), Is.EqualTo(("B", "2027-03-01T16:45:00Z")));
    }

    [Test]
    public async Task EveryChangeWritesOneEventAndOneMessage()
    {
        var call = await CreateAsync(Ship(At(1, 6)));
        var planned = await ReadAsync(await PlanAsync(call, "A", At(1, 6)));
        var moved = await ReadAsync(await PlanAsync(planned, "C", At(1, 7)));
        await ReadAsync(await Client.PostAsJsonAsync($"/api/calls/{Id(call)}/cancel", new { expectedRevision = 3 }));

        var history = await GetAsync($"/api/calls/{Id(call)}/history");

        using var scope = Assert.EnterMultipleScope();
        Assert.That(moved.GetProperty("revision").GetInt32(), Is.EqualTo(3));
        Assert.That(history.EnumerateArray().Select(entry => Text(entry, "kind")), Is.EqualTo((string[])["Cancelled", "Replanned", "Planned", "Created"]));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(4));
        Assert.That(await CountAsync("outbox_messages"), Is.EqualTo(4));
    }

    [Test]
    public async Task APlanThatBreaksRulesNamesThemAndChangesNothing()
    {
        var call = await CreateAsync(Ship(At(1, 10), draught: 6.4));

        var problem = await ProblemAsync(await PlanAsync(call, "B", At(1, 10)), HttpStatusCode.UnprocessableEntity);

        using var scope = Assert.EnterMultipleScope();
        Assert.That(
            problem.GetProperty("violations").EnumerateArray().Select(code => code.GetString()),
            Is.EqualTo((string[])["channel.depth", "berth.depth"]));
        Assert.That(await CountAsync("call_events"), Is.EqualTo(1));
    }

    [Test]
    public async Task RefusesAnOldRevisionAndACancelledCall()
    {
        var call = await CreateAsync(Ship(At(1, 6)));

        await ProblemAsync(await PlanAsync(call, "A", At(1, 6), revision: 7), HttpStatusCode.Conflict);
        await ReadAsync(await Client.PostAsJsonAsync($"/api/calls/{Id(call)}/cancel", new { expectedRevision = 1 }));
        await ProblemAsync(await PlanAsync(call, "A", At(1, 6), revision: 2), HttpStatusCode.Conflict);
        await ProblemAsync(await Client.PostAsJsonAsync($"/api/calls/{Id(call)}/cancel", new { expectedRevision = 2 }), HttpStatusCode.Conflict);
    }

    [Test]
    public async Task ChecksTheInputBeforeTheCall()
    {
        var unknown = $"/api/calls/{Guid.NewGuid()}";

        await ProblemAsync(await Client.PutAsJsonAsync($"{unknown}/plan", new { berth = "Z", arrival = At(1, 6), expectedRevision = 1 }), HttpStatusCode.BadRequest);
        await ProblemAsync(await Client.PutAsJsonAsync($"{unknown}/plan", new { berth = "A", arrival = At(1, 6), expectedRevision = 1 }), HttpStatusCode.NotFound);
        await ProblemAsync(await Client.GetAsync(new Uri($"{unknown}/suggestion", UriKind.Relative)), HttpStatusCode.NotFound);
        await ProblemAsync(await Client.GetAsync(new Uri($"{unknown}/history", UriKind.Relative)), HttpStatusCode.NotFound);
    }

    [TestCase("vesselName", "\"\"")]
    [TestCase("vesselName", "\"a\\u0000b\"")]
    [TestCase("vesselName", "\"a\\ud800b\"")]
    [TestCase("vesselName", "null")]
    [TestCase("length", "0")]
    [TestCase("length", "1e400")]
    [TestCase("draught", "\"3\"")]
    [TestCase("needsShorePower", "null")]
    [TestCase("requestedArrival", "\"tomorrow\"")]
    [TestCase("requestedArrival", "\"0001-01-01T00:00:00+05:00\"")]
    [TestCase("stayMinutes", "29")]
    [TestCase("stayMinutes", "20161")]
    [TestCase("priority", "6")]
    public async Task RefusesInvalidInput(string property, string value)
    {
        var fields = new Dictionary<string, string>
        {
            ["vesselName"] = "\"Skua\"",
            ["length"] = "80",
            ["draught"] = "3",
            ["needsShorePower"] = "false",
            ["requestedArrival"] = "\"2027-03-01T10:00:00Z\"",
            ["stayMinutes"] = "180",
            [property] = value,
        };
        var body = "{" + string.Join(',', fields.Select(field => $"\"{field.Key}\":{field.Value}")) + "}";

        await ProblemAsync(await SendJsonAsync(HttpMethod.Post, "/api/calls", body), HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ExtremeCallsDoNotStopTheOthers()
    {
        await CreateAsync(Ship(DateTimeOffset.MaxValue, stayMinutes: 20160));
        await CreateAsync(Ship(DateTimeOffset.MinValue, draught: 7e28, length: 7e28));
        var usual = await CreateAsync(Ship(At(1, 6)));

        var proposal = await GetAsync("/api/day-plan");
        var slot = await GetAsync($"/api/calls/{Id(usual)}/suggestion");
        var board = await GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z");

        using var scope = Assert.EnterMultipleScope();
        Assert.That(proposal.GetProperty("stays").EnumerateArray().Select(stay => Text(stay, "callId")), Is.EqualTo(new[] { Id(usual) }));
        Assert.That(proposal.GetProperty("leftOut").GetArrayLength(), Is.EqualTo(2));
        Assert.That(slot.GetProperty("slot").ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Object));
        Assert.That(board.GetProperty("calls").GetArrayLength(), Is.EqualTo(3));
    }

    [Test]
    public async Task OnlyOneOfTwoCompetingPlansSucceeds()
    {
        var first = await CreateAsync(Ship(At(1, 6)));
        var second = await CreateAsync(Ship(At(1, 6)));
        var third = await CreateAsync(Ship(At(1, 6)));

        var answers = await Task.WhenAll(PlanAsync(first, "A", At(1, 6)), PlanAsync(second, "A", At(1, 6)), PlanAsync(third, "C", At(1, 6)));

        Assert.That(
            answers.Select(answer => answer.StatusCode),
            Is.EquivalentTo((HttpStatusCode[])[HttpStatusCode.OK, HttpStatusCode.UnprocessableEntity, HttpStatusCode.UnprocessableEntity]));
    }
}

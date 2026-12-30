using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using SlackWater.Application.Calls;
using SlackWater.Domain;

namespace SlackWater.Api.Tests;

internal sealed class CallTests : ApiTest
{
    private const string Valid =
        """{"vesselName":"Aurora","length":80,"draught":6.4,"needsShorePower":false,"requestedArrival":"2027-03-01T10:00:00Z","stayMinutes":180}""";

    [Test]
    public async Task Create_AnswersInUtcWithTheDefaults()
    {
        var response = await PostAsync(Valid.Replace("10:00:00Z", "12:00:00+02:00", StringComparison.Ordinal));

        var call = await HarbourApi.ReadAsync<JsonElement>(response, HttpStatusCode.Created);
        Assert.Multiple(() =>
        {
            Assert.That(call.GetProperty("requestedArrival").GetString(), Is.EqualTo("2027-03-01T10:00:00Z"));
            Assert.That(call.GetProperty("priority").GetInt32(), Is.EqualTo(1));
            Assert.That(call.GetProperty("revision").GetInt32(), Is.EqualTo(1));
            Assert.That(call.GetProperty("status").GetString(), Is.EqualTo("Waiting"));
            Assert.That(call.GetProperty("plannedBerth").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(call.GetProperty("plannedArrival").ValueKind, Is.EqualTo(JsonValueKind.Null));
        });
    }

    [TestCase("\"vesselName\":\"Aurora\"", "\"vesselName\":\"\"")]
    [TestCase("\"vesselName\":\"Aurora\"", "\"vesselName\":null")]
    [TestCase("\"vesselName\":\"Aurora\"", "\"vesselName\":\"a\\u0000b\"")]
    [TestCase("\"vesselName\":\"Aurora\"", "\"vesselName\":\"\\ud800\"")]
    [TestCase("\"vesselName\":\"Aurora\",", "")]
    [TestCase("\"length\":80", "\"length\":0")]
    [TestCase("\"length\":80", "\"length\":\"80\"")]
    [TestCase("\"length\":80", "\"length\":1e99")]
    [TestCase("\"draught\":6.4", "\"draught\":-1")]
    [TestCase("\"draught\":6.4,", "")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":29")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":20161")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":30.5")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":180,\"priority\":0")]
    [TestCase("\"stayMinutes\":180", "\"stayMinutes\":180,\"priority\":6")]
    [TestCase("2027-03-01T10:00:00Z", "tomorrow")]
    [TestCase("2027-03-01T10:00:00Z", "0001-01-01T00:00:00+02:00")]
    public async Task Create_RefusesInvalidInput(string valid, string invalid)
    {
        var response = await PostAsync(Valid.Replace(valid, invalid, StringComparison.Ordinal));

        await HarbourApi.ReadProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.That(await Api.CountAsync("ship_calls"), Is.Zero);
    }

    [Test]
    public async Task Create_TakesANameOfHundredCharactersAndNoMore()
    {
        var longest = await PostAsync(Valid.Replace("Aurora", new string('a', 100), StringComparison.Ordinal));
        var tooLong = await PostAsync(Valid.Replace("Aurora", new string('a', 101), StringComparison.Ordinal));

        Assert.That(longest.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        await HarbourApi.ReadProblemAsync(tooLong, HttpStatusCode.BadRequest);
    }

    [TestCase("2027-03-01T10:00:00Z", 180, "B", "2027-03-01T16:45:00Z")]
    [TestCase("2027-03-01T08:00:00Z", 540, "A", "2027-03-01T08:00:00Z")]
    public async Task Suggestion_IsTheFirstSlot(string requested, int stay, string berth, string arrival)
    {
        var call = await Api.CreateCallAsync(requested, stay);

        var suggestion = await Api.GetAsync<SuggestionResponse>($"/api/calls/{call.Id}/suggestion");

        Assert.That(suggestion.Slot, Is.EqualTo(new SlotResponse(berth, DateTimeOffset.Parse(arrival, null))));
    }

    [Test]
    public async Task Suggestion_IsNullWhenNothingFits()
    {
        var call = await Api.CreateCallAsync(stayMinutes: 300);

        var suggestion = await Api.GetAsync<SuggestionResponse>($"/api/calls/{call.Id}/suggestion");

        Assert.That(suggestion.Slot, Is.Null);
    }

    [Test]
    public async Task UnknownCall_IsNotFound()
    {
        var unknown = await Api.CreateCallAsync() with { Id = Guid.NewGuid() };

        HttpResponseMessage[] answers =
        [
            await Api.Client.GetAsync($"/api/calls/{unknown.Id}/suggestion"),
            await Api.Client.GetAsync($"/api/calls/{unknown.Id}/history"),
            await Api.PutPlanAsync(unknown, "B", "2027-03-01T16:45:00Z"),
            await Api.CancelAsync(unknown),
        ];

        foreach (var answer in answers)
        {
            await HarbourApi.ReadProblemAsync(answer, HttpStatusCode.NotFound);
        }
    }

    [Test]
    public async Task Cancel_EndsTheCall()
    {
        var call = await Api.CreateCallAsync();

        var cancelled = await HarbourApi.ReadAsync<CallResponse>(await Api.CancelAsync(call));

        Assert.That(cancelled, Is.EqualTo(call with { Status = CallStatus.Cancelled, Revision = 2 }));
        await HarbourApi.ReadProblemAsync(await Api.CancelAsync(cancelled), HttpStatusCode.Conflict);
        var plan = await Api.PutPlanAsync(cancelled, "B", "2027-03-01T16:45:00Z");
        await HarbourApi.ReadProblemAsync(plan, HttpStatusCode.Conflict);
    }

    [Test]
    public async Task EveryChange_WritesOneEventAndOneOutboxMessage()
    {
        var call = await Api.CreateCallAsync();
        call = await Api.PlanAsync(call, "B", "2027-03-01T16:45:00Z");
        call = await Api.PlanAsync(call, "A", "2027-03-01T16:45:00Z");
        await Api.Client.PostAsJsonAsync(
            "/api/closures",
            new { from = "2027-03-01T16:00:00Z", to = "2027-03-01T16:30:00Z", reason = "Fog" });
        await Api.CancelAsync(call with { Revision = call.Revision + 1 });

        var history = await Api.GetAsync<EventResponse[]>($"/api/calls/{call.Id}/history");

        CallEventKind[] newestFirst =
        [
            CallEventKind.Cancelled,
            CallEventKind.ClosureAffected,
            CallEventKind.Replanned,
            CallEventKind.Planned,
            CallEventKind.Created,
        ];
        Assert.That(history.Select(entry => entry.Kind), Is.EqualTo(newestFirst));
        Assert.That(await Api.CountAsync("outbox_messages"), Is.EqualTo(newestFirst.Length));
    }

    private Task<HttpResponseMessage> PostAsync(string body) =>
        Api.Client.PostAsync("/api/calls", new StringContent(body, Encoding.UTF8, "application/json"));
}

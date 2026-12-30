using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using SlackWater.Application.Board;
using SlackWater.Application.Calls;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Tests;

internal sealed class RobustnessTests : ApiTest
{
    [TestCase("GET", "/nowhere", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/board", HttpStatusCode.MethodNotAllowed)]
    [TestCase("GET", "/api/calls/none/suggestion", HttpStatusCode.BadRequest)]
    public async Task EveryError_IsAProblemWhateverTheCallerAccepts(string method, string address, HttpStatusCode status)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), address);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));

        await HarbourApi.ReadProblemAsync(await Api.Client.SendAsync(request), status);
    }

    [TestCase("{", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("hello", "text/plain", HttpStatusCode.UnsupportedMediaType)]
    public async Task ABodyThatIsNotJson_IsAProblem(string body, string mediaType, HttpStatusCode status)
    {
        var response = await Api.Client.PostAsync("/api/closures", new StringContent(body, Encoding.UTF8, mediaType));

        await HarbourApi.ReadProblemAsync(response, status);
    }

    [Test]
    public async Task UnusualCallsAndClosures_DoNotStopTheOthers()
    {
        await Api.CreateCallAsync("0001-01-01T00:00:00Z", stayMinutes: 20160);
        await Api.CreateCallAsync("9999-12-31T23:59:59.9999999Z", stayMinutes: 20160);
        var huge = await Api.CreateCallAsync(length: 79228162514264337593543950335m, draught: 79228162514264337593543950335m);
        await Api.Client.PostAsJsonAsync(
            "/api/closures",
            new { from = "0001-01-01T00:00:00Z", to = "2027-03-01T00:00:00Z", reason = "Not built yet" });
        await Api.Client.PostAsJsonAsync(
            "/api/closures",
            new { from = "2027-03-04T00:00:00Z", to = "9999-12-31T23:59:59.9999999Z", reason = "Silted up" });
        var normal = await Api.CreateCallAsync();

        await Api.GetAsync<BoardResponse>("/api/board?from=0001-01-01T00:00:00Z&to=0001-01-02T00:00:00Z");
        await Api.GetAsync<BoardResponse>("/api/board?from=9999-12-31T00:00:00Z&to=9999-12-31T23:59:59Z");
        var board = await Api.GetAsync<BoardResponse>("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z");
        Assert.That(board.Calls, Has.Count.EqualTo(4));
        foreach (var call in board.Calls)
        {
            var suggestion = await Api.GetAsync<SuggestionResponse>($"/api/calls/{call.Id}/suggestion");
            Assert.That(suggestion.Slot is not null, Is.EqualTo(call.Id == normal.Id));
        }

        var plan = await Api.GetAsync<DayPlanResponse>("/api/day-plan");
        Assert.That(plan.Stays.Select(stay => stay.CallId), Is.EqualTo(new[] { normal.Id }));
        var refused = await Api.PutPlanAsync(huge, "C", "9999-12-31T23:59:00Z");
        await HarbourApi.ReadProblemAsync(refused, HttpStatusCode.UnprocessableEntity);
    }

    [Test]
    public async Task Health_FollowsTheDatabase()
    {
        Assert.That((await Api.Client.GetAsync("/health")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

        await Api.DropDatabaseAsync();

        await HarbourApi.ReadProblemAsync(await Api.Client.GetAsync("/health"), HttpStatusCode.ServiceUnavailable);
        var board = await Api.Client.GetAsync("/api/board?from=2027-03-01&to=2027-03-02");
        await HarbourApi.ReadProblemAsync(board, HttpStatusCode.InternalServerError);
    }
}

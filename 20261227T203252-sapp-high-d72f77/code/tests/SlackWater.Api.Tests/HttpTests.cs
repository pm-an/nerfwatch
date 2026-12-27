using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using NUnit.Framework;

namespace SlackWater.Api.Tests;

public class HttpTests : ApiTest
{
    [Test]
    public async Task IsHealthyWhenTheDatabaseAnswers()
    {
        var response = await Client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task EveryErrorIsAProblemDocument()
    {
        await ProblemAsync(await Client.GetAsync(new Uri("/api/nowhere", UriKind.Relative)), HttpStatusCode.NotFound);
        await ProblemAsync(await Client.GetAsync(new Uri("/api/calls/not-a-guid/history", UriKind.Relative)), HttpStatusCode.NotFound);
        await ProblemAsync(await Client.DeleteAsync(new Uri("/api/closures", UriKind.Relative)), HttpStatusCode.MethodNotAllowed);
        await ProblemAsync(await SendJsonAsync(HttpMethod.Post, "/api/calls", "not json"), HttpStatusCode.BadRequest);
        await ProblemAsync(await SendJsonAsync(HttpMethod.Post, "/api/calls", "null"), HttpStatusCode.BadRequest);
        await ProblemAsync(await SendJsonAsync(HttpMethod.Post, "/api/calls", "{}", "text/plain"), HttpStatusCode.UnsupportedMediaType);
    }

    [Test]
    public async Task AProblemIsJsonEvenWhenTheClientAsksForSomethingElse()
    {
        Client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));

        await ProblemAsync(await Client.GetAsync(new Uri("/api/nowhere", UriKind.Relative)), HttpStatusCode.NotFound);
    }

    /// <summary>The board is typed from openapi.json, so the answers must have exactly those properties.</summary>
    [Test]
    public async Task AnswersHaveTheShapesOfTheContract()
    {
        var contract = JsonDocument.Parse(await File.ReadAllTextAsync(ContractPath())).RootElement.GetProperty("components").GetProperty("schemas");
        var call = await CreateAsync(Ship(At(1, 6)));

        var board = await GetAsync("/api/board?from=2027-03-01T00:00:00Z&to=2027-03-03T00:00:00Z");
        var proposal = await GetAsync("/api/day-plan");
        var suggestion = await GetAsync($"/api/calls/{Id(call)}/suggestion");

        using var scope = Assert.EnterMultipleScope();
        AssertShape(contract, "CallResponse", call);
        AssertShape(contract, "BoardResponse", board);
        AssertShape(contract, "Berth", board.GetProperty("berths")[0]);
        AssertShape(contract, "TidePoint", board.GetProperty("tides")[0]);
        AssertShape(contract, "RulesResponse", board.GetProperty("rules")[0]);
        AssertShape(contract, "DayPlanResponse", proposal);
        AssertShape(contract, "DayPlanStay", proposal.GetProperty("stays")[0]);
        AssertShape(contract, "SlotResponse", suggestion.GetProperty("slot"));
        AssertShape(contract, "EventResponse", (await GetAsync($"/api/calls/{Id(call)}/history"))[0]);
    }

    private static void AssertShape(JsonElement contract, string schema, JsonElement answer)
    {
        var expected = contract.GetProperty(schema).GetProperty("required").EnumerateArray().Select(name => name.GetString());
        Assert.That(answer.EnumerateObject().Select(property => property.Name), Is.EquivalentTo(expected), schema);
    }

    private static string ContractPath()
    {
        var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "SlackWater.slnx")))
        {
            folder = folder.Parent;
        }

        return Path.Combine(folder!.FullName, "web", "openapi.json");
    }
}

using System.Net;
using System.Text;

namespace SlackWater.Api.Tests;

public class ErrorTests : ApiTest
{
    private static readonly string _unknownCall = $"/api/calls/{Guid.NewGuid()}";

    [TestCase("GET", "/nowhere", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/not-an-id/history", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/board", HttpStatusCode.MethodNotAllowed)]
    [TestCase("GET", "/api/closures", HttpStatusCode.MethodNotAllowed)]
    public async Task Wrong_address_or_method_is_a_problem_document(string method, string address, HttpStatusCode expected) =>
        await SendAsync(new HttpMethod(method), address, expected: expected);

    [TestCase("text/html")]
    [TestCase("image/png")]
    public async Task Client_that_does_not_ask_for_json_gets_a_problem_document_too(string accept)
    {
        Client.DefaultRequestHeaders.Add("Accept", accept);

        await SendAsync(HttpMethod.Get, "/nowhere", expected: HttpStatusCode.NotFound);
        await SendAsync(HttpMethod.Get, $"{_unknownCall}/history", expected: HttpStatusCode.NotFound);
        await SendAsync(HttpMethod.Get, "/api/board", expected: HttpStatusCode.BadRequest);
    }

    [TestCase("")]
    [TestCase("not json")]
    [TestCase("null")]
    [TestCase("[]")]
    [TestCase("{}")]
    public async Task Body_that_cannot_be_read_is_a_400(string body)
    {
        foreach (var (method, address) in new[]
        {
            (HttpMethod.Post, "/api/calls"), (HttpMethod.Post, "/api/closures"), (HttpMethod.Put, "/api/day-plan"),
            (HttpMethod.Put, $"{_unknownCall}/plan"), (HttpMethod.Post, $"{_unknownCall}/cancel"),
        })
        {
            await SendTextAsync(method, address, body, "application/json", HttpStatusCode.BadRequest);
        }
    }

    [Test]
    public async Task Body_of_another_type_is_a_415() =>
        await SendTextAsync(HttpMethod.Post, "/api/calls", "<call/>", "application/xml", HttpStatusCode.UnsupportedMediaType);

    [TestCase("history")]
    [TestCase("suggestion")]
    public async Task Unknown_call_is_a_404(string part) =>
        await SendAsync(HttpMethod.Get, $"{_unknownCall}/{part}", expected: HttpStatusCode.NotFound);

    [Test]
    public async Task Health_answers_while_the_database_does()
    {
        using var response = await Client.GetAsync("/health");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    private async Task SendTextAsync(HttpMethod method, string address, string body, string type, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(method, address) { Content = new StringContent(body, Encoding.UTF8, type) };
        using var response = await Client.SendAsync(request);
        await ReadAsync(response, expected);
    }
}

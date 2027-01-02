using System.Net;
using System.Text;

namespace SlackWater.Api.Tests;

public sealed class ProblemTests : ApiTest
{
    [TestCase("GET", "/api/nowhere", HttpStatusCode.NotFound)]
    [TestCase("GET", "/api/calls/not-an-id/history", HttpStatusCode.NotFound)]
    [TestCase("DELETE", "/api/calls", HttpStatusCode.MethodNotAllowed)]
    [TestCase("GET", "/api/board", HttpStatusCode.BadRequest)]
    public async Task Describes_every_failure_even_to_a_client_that_asks_for_html(string method, string address, HttpStatusCode status)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), address);
        request.Headers.Accept.ParseAdd("text/html");

        using var response = await Client.SendAsync(request);

        await AssertProblemAsync(response, status);
    }

    [TestCase("not json", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("null", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("[]", "application/json", HttpStatusCode.BadRequest)]
    [TestCase("<call />", "text/xml", HttpStatusCode.UnsupportedMediaType)]
    public async Task Describes_what_is_wrong_with_an_unusual_body(string body, string contentType, HttpStatusCode status)
    {
        using var response = await Client.PostAsync("/api/calls", new StringContent(body, Encoding.UTF8, contentType));

        await AssertProblemAsync(response, status);
    }
}

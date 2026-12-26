using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DevCompass.EP07;
using Xunit;

namespace DevCompass.EP07.Tests;

public sealed class AiClientTests
{
    private static readonly AiRequest Ticket =
        new("Suggest a short support reply", "I forgot my demo account password.");

    [Fact]
    public async Task SuccessReturnsExpectedDraft()
    {
        using var http = CreateHttp(new MockAiHandler(
            DemoScenario.Success, NewSignal()));
        var assistant = new SupportTicketAssistant(new AiClient(http));

        var result = await assistant.SuggestReplyAsync(Ticket.Message, CancellationToken.None);

        Assert.Equal("Use the password reset link on the sign-in page.", result);
    }

    [Fact]
    public async Task UnavailableReturnsControlledErrorWithoutRetry()
    {
        int calls = 0;
        using var http = CreateHttp(new StubHandler((_, _) =>
        {
            calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }));
        var client = new AiClient(http);
        var error = await Assert.ThrowsAsync<AiServiceException>(
            () => client.SuggestReplyAsync(Ticket, CancellationToken.None));

        Assert.Equal("Service unavailable; please try again later.", error.Message);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task CallerCancellationReachesWaitingMock()
    {
        using var cts = new CancellationTokenSource();
        var started = NewSignal();
        using var http = CreateHttp(new MockAiHandler(DemoScenario.Cancel, started));
        var client = new AiClient(http);
        var completion = client.SuggestReplyAsync(Ticket, cts.Token);

        try
        {
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(completion.IsCompleted);
            cts.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                async () => await completion.WaitAsync(TimeSpan.FromSeconds(5)));
        }
        finally
        {
            cts.Cancel();
        }
    }

    [Fact]
    public async Task OutgoingRequestHasExpectedMethodUriAndJson()
    {
        using var http = CreateHttp(new StubHandler(async (request, ct) =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal(new Uri("https://demo.invalid/demo/respond"), request.RequestUri);
            Assert.Equal("application/json", request.Content!.Headers.ContentType!.MediaType);
            using var body = JsonDocument.Parse(await request.Content.ReadAsStringAsync(ct));
            Assert.Equal(Ticket.Instruction, body.RootElement.GetProperty("instruction").GetString());
            Assert.Equal(Ticket.Message, body.RootElement.GetProperty("message").GetString());
            Assert.Equal(2, body.RootElement.EnumerateObject().Count());
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new AiReply("synthetic draft"))
            };
        }));

        var assistant = new SupportTicketAssistant(new AiClient(http));
        Assert.Equal("synthetic draft",
            await assistant.SuggestReplyAsync(Ticket.Message, CancellationToken.None));
    }

    [Theory]
    [InlineData("not-json")]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("{\"text\":\"\"}")]
    [InlineData("{\"text\":\"   \"}")]
    [InlineData("null")]
    public async Task BadSuccessBodyFailsSafely(string payload)
    {
        using var http = CreateHttp(new StubHandler((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            })));
        var error = await Assert.ThrowsAsync<AiServiceException>(
            () => new AiClient(http).SuggestReplyAsync(Ticket, CancellationToken.None));

        Assert.Equal("AI service returned an invalid reply.", error.Message);
    }

    [Theory]
    [InlineData("GET", "https://demo.invalid/demo/respond")]
    [InlineData("POST", "https://demo.invalid/other")]
    [InlineData("POST", "https://outside.invalid/demo/respond")]
    public async Task MockRejectsUnexpectedRouteWithoutNetwork(string method, string uri)
    {
        using var http = CreateHttp(new MockAiHandler(DemoScenario.Success, NewSignal()));
        using var request = new HttpRequestMessage(new HttpMethod(method), uri);
        using var response = await http.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static TaskCompletionSource NewSignal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static HttpClient CreateHttp(HttpMessageHandler handler) =>
        new(handler) { BaseAddress = new Uri("https://demo.invalid/") };

    private sealed class StubHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            send(request, cancellationToken);
    }
}

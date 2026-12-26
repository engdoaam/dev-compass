using System.Net;
using System.Net.Http.Json;

namespace DevCompass.EP07;

public sealed class MockAiHandler(
    DemoScenario scenario, TaskCompletionSource requestStarted) : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request.Method != HttpMethod.Post ||
            request.RequestUri?.Host != "demo.invalid" ||
            request.RequestUri.AbsolutePath != "/demo/respond")
        {
            return new HttpResponseMessage(HttpStatusCode.BadRequest);
        }

        if (scenario == DemoScenario.Cancel)
        {
            requestStarted.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException("Expected cancellation.");
        }

        if (scenario == DemoScenario.Unavailable)
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(
                new AiReply("Use the password reset link on the sign-in page."))
        };
    }
}

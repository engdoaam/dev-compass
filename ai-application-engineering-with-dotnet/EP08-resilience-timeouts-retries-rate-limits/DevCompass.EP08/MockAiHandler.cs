using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;

namespace DevCompass.EP08;

public sealed class MockAiHandler(
    DemoScenario scenario, DemoTrace trace, TimeProvider clock) : HttpMessageHandler
{
    public const string Draft = "Use the password reset link on the sign-in page.";

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request.Method != HttpMethod.Post ||
            request.RequestUri != new Uri("https://demo.invalid/demo/respond"))
            return new HttpResponseMessage(HttpStatusCode.BadRequest);

        var json = await request.Content!.ReadAsStringAsync(cancellationToken);
        int attempt = trace.RecordAttempt(request, json);
        if (scenario is DemoScenario.Timeout or DemoScenario.Cancel)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException("Expected cancellation.");
        }

        if (scenario == DemoScenario.Transport)
            throw new HttpRequestException("Synthetic transport failure.");

        if (scenario == DemoScenario.Unavailable ||
            (scenario == DemoScenario.Recover503 && attempt <= 2) ||
            (scenario == DemoScenario.CancelBackoff && attempt == 1))
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

        if (scenario == DemoScenario.Rate429Budget ||
            (IsRateLimit(scenario) && attempt == 1))
            return RateLimited(scenario, clock);

        var status = scenario switch
        {
            DemoScenario.Bad400 => HttpStatusCode.BadRequest,
            DemoScenario.Bad401 => HttpStatusCode.Unauthorized,
            DemoScenario.Bad403 => HttpStatusCode.Forbidden,
            DemoScenario.Bad500 => HttpStatusCode.InternalServerError,
            DemoScenario.Bad408 => HttpStatusCode.RequestTimeout,
            _ => HttpStatusCode.OK
        };
        if (status != HttpStatusCode.OK)
            return new HttpResponseMessage(status);

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = scenario switch
            {
                DemoScenario.InvalidJson => new StringContent("not-json", Encoding.UTF8, "application/json"),
                DemoScenario.EmptyText => JsonContent.Create(new AiReply(" ")),
                _ => JsonContent.Create(new AiReply(Draft))
            }
        };
    }

    private static bool IsRateLimit(DemoScenario scenario) => scenario is
        DemoScenario.Rate429 or DemoScenario.Rate429Missing or
        DemoScenario.Rate429Malformed or DemoScenario.Rate429Elapsed;

    private static HttpResponseMessage RateLimited(DemoScenario scenario, TimeProvider clock)
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        switch (scenario)
        {
            case DemoScenario.Rate429:
                response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(1));
                break;
            case DemoScenario.Rate429Budget:
                response.Headers.RetryAfter = new RetryConditionHeaderValue(clock.GetUtcNow().AddSeconds(30));
                break;
            case DemoScenario.Rate429Malformed:
                response.Headers.TryAddWithoutValidation("Retry-After", "invalid");
                break;
            case DemoScenario.Rate429Elapsed:
                response.Headers.RetryAfter = new RetryConditionHeaderValue(clock.GetUtcNow().AddSeconds(-10));
                break;
        }
        return response;
    }
}

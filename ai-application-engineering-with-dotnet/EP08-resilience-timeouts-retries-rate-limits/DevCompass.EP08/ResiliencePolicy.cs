using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.Timeout;

namespace DevCompass.EP08;

public static class ResiliencePolicy
{
    public static readonly TimeSpan TotalBudget = TimeSpan.FromSeconds(8);
    public static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan InitialDelay = TimeSpan.FromMilliseconds(500);
    public static readonly TimeSpan MaxFallbackDelay = TimeSpan.FromSeconds(2);
    public const int MaxRetries = 2;

    public static IServiceCollection AddOfflineDemoClient(this IServiceCollection services,
        Uri baseAddress, DemoScenario scenario, bool replaySafeMock, DemoTrace trace,
        TimeProvider clock, bool useJitter = true)
    {
        // The opt-in exists only in this transport-isolated demonstration.
        if (baseAddress != new Uri("https://demo.invalid/"))
            throw new ArgumentException("Only the offline mock origin is allowed.");

        services.AddHttpClient<IAiService, AiClient>(client =>
        {
            client.BaseAddress = baseAddress;
            client.Timeout = Timeout.InfiniteTimeSpan;
        })
        .ConfigurePrimaryHttpMessageHandler(() =>
            new MockAiHandler(scenario, trace, clock))
        .AddResilienceHandler("offline-mock", pipeline =>
            Configure(pipeline, replaySafeMock, trace, clock, useJitter));

        services.AddTransient<SupportTicketAssistant>();
        return services;
    }

    private static void Configure(ResiliencePipelineBuilder<HttpResponseMessage> pipeline,
        bool replaySafeMock, DemoTrace trace, TimeProvider clock, bool useJitter)
    {
        pipeline.TimeProvider = clock;
        pipeline.AddTimeout(new TimeoutStrategyOptions
        {
            Name = "total-handler-budget",
            Timeout = TotalBudget,
            OnTimeout = _ =>
            {
                trace.MarkTotalBudgetExpired();
                return default;
            }
        });

        if (replaySafeMock)
        {
            pipeline.AddRetry(new HttpRetryStrategyOptions
            {
                Name = "mock-only-retry",
                MaxRetryAttempts = MaxRetries,
                Delay = InitialDelay,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = useJitter,
                MaxDelay = MaxFallbackDelay,
                ShouldHandle = args => ValueTask.FromResult(
                    !args.Context.CancellationToken.IsCancellationRequested &&
                    (args.Outcome.Exception is TimeoutRejectedException ||
                     args.Outcome.Result?.StatusCode is
                         HttpStatusCode.ServiceUnavailable or HttpStatusCode.TooManyRequests)),
                ShouldRetryAfterHeader = false,
                DelayGenerator = args => ValueTask.FromResult(
                    RetryAfterDelay(args.Outcome.Result, clock.GetUtcNow())),
                OnRetry = args =>
                {
                    trace.RecordRetry(args.AttemptNumber + 1, args.RetryDelay);
                    return default;
                }
            });
        }

        pipeline.AddTimeout(new TimeoutStrategyOptions
        {
            Name = "attempt-timeout",
            Timeout = AttemptTimeout
        });
    }

    // Null lets Polly choose exponential fallback with jitter. Zero is valid.
    // Never shorten a valid header: the outer timeout can interrupt the wait.
    public static TimeSpan? RetryAfterDelay(HttpResponseMessage? response, DateTimeOffset now)
    {
        var hint = response?.Headers.RetryAfter;
        if (hint?.Delta is TimeSpan delta && delta >= TimeSpan.Zero)
            return delta;
        if (hint?.Date is DateTimeOffset date)
            return date > now ? date - now : TimeSpan.Zero;
        return null;
    }
}

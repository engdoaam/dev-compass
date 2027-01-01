using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Polly.Timeout;
using Xunit;

namespace DevCompass.EP08.Tests;

public sealed class ResilienceTests
{
    private static readonly TimeSpan Guard = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan HalfSecond = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

    [Fact] // D01
    public async Task SuccessMakesOneAttempt()
    {
        using var demo = new Demo(DemoScenario.Success);
        Assert.Equal(MockAiHandler.Draft, await demo.Send().WaitAsync(Guard));
        Assert.Single(demo.Trace.Attempts);
        Assert.Empty(demo.Trace.Retries);
    }

    [Fact] // D02 + D12
    public async Task Safe503RecoversAfterTwoExactBackoffsAndIdenticalRequests()
    {
        using var demo = new Demo(DemoScenario.Recover503);
        var reply = demo.Send();
        await demo.Clock.AdvanceTimerAsync(HalfSecond);
        await demo.Clock.AdvanceTimerAsync(OneSecond);
        Assert.Equal(MockAiHandler.Draft, await reply.WaitAsync(Guard));
        Assert.Equal([HalfSecond, OneSecond], demo.Trace.Retries.Select(r => r.Delay).ToArray());
        Assert.Equal([TimeSpan.Zero, HalfSecond, HalfSecond + OneSecond],
            demo.Trace.Attempts.Select(a => a.At).ToArray());

        Assert.Equal(3, demo.Trace.Attempts.Count);
        foreach (var attempt in demo.Trace.Attempts)
        {
            Assert.Equal("POST", attempt.Method);
            Assert.Equal("https://demo.invalid/demo/respond", attempt.Uri);
            using var json = JsonDocument.Parse(attempt.Json);
            Assert.Equal(2, json.RootElement.EnumerateObject().Count());
            Assert.Equal("Suggest a short support reply", json.RootElement.GetProperty("instruction").GetString());
            Assert.Equal("I forgot my demo account password.", json.RootElement.GetProperty("message").GetString());
            Assert.Equal(demo.Trace.Attempts[0].Json, attempt.Json);
        }
    }

    [Fact] // D03
    public async Task UnapprovedReplayMakesOnlyOneCall()
    {
        using var demo = new Demo(DemoScenario.Recover503, replaySafeMock: false);
        var error = await Assert.ThrowsAsync<AiServiceException>(() => demo.Send().WaitAsync(Guard));
        Assert.Equal("Service unavailable; please try again later.", error.Message);
        Assert.Single(demo.Trace.Attempts);
        Assert.Empty(demo.Trace.Retries);
    }

    [Fact] // D04
    public async Task RetryAfterDeltaTakesPrecedenceOverExponentialDelay()
    {
        using var demo = new Demo(DemoScenario.Rate429);
        var reply = demo.Send();
        await demo.Clock.WaitForTimerAsync(OneSecond);
        demo.Clock.Advance(TimeSpan.FromMilliseconds(999));
        Assert.Single(demo.Trace.Attempts);
        Assert.False(reply.IsCompleted);
        demo.Clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(MockAiHandler.Draft, await reply.WaitAsync(Guard));
        Assert.Equal(2, demo.Trace.Attempts.Count);
        Assert.Equal(OneSecond, demo.Trace.Attempts[1].At);
        Assert.Equal(OneSecond, Assert.Single(demo.Trace.Retries).Delay);
    }

    [Fact] // D05
    public async Task FutureHttpDateIsNotShortenedToFitRemainingBudget()
    {
        using var demo = new Demo(DemoScenario.Rate429Budget);
        var reply = demo.Send();
        await demo.Clock.WaitForTimerAsync(TimeSpan.FromSeconds(30));
        demo.Clock.Advance(TimeSpan.FromSeconds(7.999));
        Assert.Single(demo.Trace.Attempts);
        Assert.False(reply.IsCompleted);
        demo.Clock.Advance(TimeSpan.FromMilliseconds(1));
        await Assert.ThrowsAsync<TimeoutRejectedException>(() => reply.WaitAsync(Guard));
        Assert.True(demo.Trace.TotalBudgetExpired);
        Assert.Single(demo.Trace.Attempts);
        Assert.Equal(TimeSpan.FromSeconds(30), Assert.Single(demo.Trace.Retries).Delay);
    }

    [Fact] // D05/D11
    public void PositiveHttpDateWithinBudgetMapsToExactDelay()
    {
        var now = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        using var response = new HttpResponseMessage(System.Net.HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(
            now.AddSeconds(3));
        Assert.Equal(TimeSpan.FromSeconds(3), ResiliencePolicy.RetryAfterDelay(response, now));
    }

    [Fact] // D06
    public async Task ExhaustionNeverReturnsADraft()
    {
        using var demo = new Demo(DemoScenario.Unavailable);
        var reply = demo.Send();
        await demo.Clock.AdvanceTimerAsync(HalfSecond);
        await demo.Clock.AdvanceTimerAsync(OneSecond);
        var error = await Assert.ThrowsAsync<AiServiceException>(() => reply.WaitAsync(Guard));
        Assert.Equal("Service unavailable; please try again later.", error.Message);
        Assert.Equal(3, demo.Trace.Attempts.Count);
        Assert.Equal(2, demo.Trace.Retries.Count);
    }

    [Fact] // D07
    public async Task EachAttemptTimeoutIsBoundedAndNotCallerCancellation()
    {
        using var demo = new Demo(DemoScenario.Timeout);
        var start = demo.Clock.GetUtcNow();
        var reply = demo.Send();
        await demo.Clock.AdvanceTimerAsync(ResiliencePolicy.AttemptTimeout);
        await demo.Clock.AdvanceTimerAsync(HalfSecond);
        await demo.Clock.AdvanceTimerAsync(ResiliencePolicy.AttemptTimeout);
        await demo.Clock.AdvanceTimerAsync(OneSecond);
        await demo.Clock.AdvanceTimerAsync(ResiliencePolicy.AttemptTimeout);

        await Assert.ThrowsAsync<TimeoutRejectedException>(() => reply.WaitAsync(Guard));
        Assert.False(demo.Trace.TotalBudgetExpired);
        Assert.Equal(3, demo.Trace.Attempts.Count);
        Assert.Equal([TimeSpan.Zero, TimeSpan.FromSeconds(2.5), TimeSpan.FromSeconds(5.5)],
            demo.Trace.Attempts.Select(a => a.At).ToArray());
        Assert.Equal(TimeSpan.FromSeconds(7.5), demo.Clock.GetUtcNow() - start);
    }

    [Fact] // D08a
    public async Task CallerCancellationDuringAttemptNeverRetries()
    {
        using var demo = new Demo(DemoScenario.Cancel);
        using var caller = new CancellationTokenSource();
        var reply = demo.Send(caller.Token);
        await demo.Trace.FirstAttemptStarted.Task.WaitAsync(Guard);
        caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => reply.WaitAsync(Guard));
        Assert.Single(demo.Trace.Attempts);
        Assert.Empty(demo.Trace.Retries);
        Assert.False(demo.Trace.TotalBudgetExpired);
    }

    [Fact] // D08b
    public async Task CallerCancellationDuringBackoffNeverMakesSecondCall()
    {
        using var demo = new Demo(DemoScenario.CancelBackoff);
        using var caller = new CancellationTokenSource();
        var reply = demo.Send(caller.Token);
        await demo.Clock.WaitForTimerAsync(HalfSecond);
        caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => reply.WaitAsync(Guard));
        demo.Clock.Advance(TimeSpan.FromSeconds(20));
        Assert.Single(demo.Trace.Attempts);
        Assert.Single(demo.Trace.Retries);
        Assert.False(demo.Trace.TotalBudgetExpired);
    }

    [Theory] // D09
    [InlineData(DemoScenario.Bad400, 400)]
    [InlineData(DemoScenario.Bad401, 401)]
    [InlineData(DemoScenario.Bad403, 403)]
    [InlineData(DemoScenario.Bad500, 500)]
    [InlineData(DemoScenario.Bad408, 408)]
    public async Task StatusOutsideSelectedPolicyDoesNotRetry(DemoScenario scenario, int status)
    {
        using var demo = new Demo(scenario);
        var error = await Assert.ThrowsAsync<AiServiceException>(() => demo.Send().WaitAsync(Guard));
        Assert.Equal($"AI service returned HTTP {status}.", error.Message);
        Assert.Single(demo.Trace.Attempts);
        Assert.Empty(demo.Trace.Retries);
    }

    [Theory] // D10
    [InlineData(DemoScenario.InvalidJson)]
    [InlineData(DemoScenario.EmptyText)]
    public async Task Invalid200BodyIsRejectedAfterHandlerWithoutRetry(DemoScenario scenario)
    {
        using var demo = new Demo(scenario);
        var error = await Assert.ThrowsAsync<AiServiceException>(() => demo.Send().WaitAsync(Guard));
        Assert.Equal("AI service returned an invalid reply.", error.Message);
        Assert.Single(demo.Trace.Attempts);
        Assert.Empty(demo.Trace.Retries);
    }

    [Theory] // D11
    [InlineData(DemoScenario.Rate429Missing, 500)]
    [InlineData(DemoScenario.Rate429Malformed, 500)]
    [InlineData(DemoScenario.Rate429Elapsed, 0)]
    public async Task MissingMalformedAndElapsedRetryAfterAreBounded(DemoScenario scenario, int ms)
    {
        using var demo = new Demo(scenario);
        var reply = demo.Send();
        var delay = TimeSpan.FromMilliseconds(ms);
        await demo.Clock.AdvanceTimerAsync(delay);
        Assert.Equal(MockAiHandler.Draft, await reply.WaitAsync(Guard));
        Assert.Equal(delay, Assert.Single(demo.Trace.Retries).Delay);
        Assert.Equal(2, demo.Trace.Attempts.Count);
        Assert.Equal(delay, demo.Trace.Attempts[1].At);
    }

    [Fact] // D11 + jitter configuration (not fixed delay)
    public async Task JitteredFallbackRemainsWithinConfiguredCap()
    {
        // Jitter is intentionally random. Test its invariant using real timers;
        // exact virtual-time tests above disable jitter.
        var clock = TimeProvider.System;
        var trace = new DemoTrace(clock);
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddOfflineDemoClient(new Uri("https://demo.invalid/"),
            DemoScenario.Rate429Missing, true, trace, clock, useJitter: true);
        using var host = builder.Build();
        using var scope = host.Services.CreateScope();
        var assistant = scope.ServiceProvider.GetRequiredService<SupportTicketAssistant>();
        var reply = assistant.SuggestReplyAsync("I forgot my demo account password.", default);
        await trace.FirstRetryScheduled.Task.WaitAsync(Guard);
        Assert.InRange(Assert.Single(trace.Retries).Delay,
            TimeSpan.Zero, ResiliencePolicy.MaxFallbackDelay);
        Assert.Equal(MockAiHandler.Draft, await reply.WaitAsync(Guard));
        Assert.Equal(2, trace.Attempts.Count);
    }

    [Theory] // D12
    [InlineData("GET", "https://demo.invalid/demo/respond")]
    [InlineData("POST", "https://demo.invalid/other")]
    [InlineData("POST", "https://outside.invalid/demo/respond")]
    public async Task MockRejectsUnexpectedRequestWithoutForwarding(string method, string uri)
    {
        var clock = new ControlledClock();
        var trace = new DemoTrace(clock);
        using var http = new HttpClient(new MockAiHandler(DemoScenario.Success, trace, clock));
        using var request = new HttpRequestMessage(new HttpMethod(method), uri);
        using var response = await http.SendAsync(request);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(trace.Attempts);
    }

    [Fact] // D12
    public void RegistrationRejectsExternalOriginEvenWhenReplayIsEnabled()
    {
        var clock = new ControlledClock();
        Assert.Throws<ArgumentException>(() => new ServiceCollection().AddOfflineDemoClient(
            new Uri("https://outside.invalid/"), DemoScenario.Recover503, true,
            new DemoTrace(clock), clock));
    }

    [Fact] // D08/D14
    public async Task AlreadyCanceledCallerNeverReachesTransport()
    {
        using var demo = new Demo(DemoScenario.Success);
        using var caller = new CancellationTokenSource();
        caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => demo.Send(caller.Token).WaitAsync(Guard));
        Assert.Empty(demo.Trace.Attempts);
        Assert.Empty(demo.Trace.Retries);
    }

    [Fact] // D14
    public async Task TransportExceptionIsNotAmongSelectedRetryOutcomes()
    {
        using var demo = new Demo(DemoScenario.Transport);
        await Assert.ThrowsAsync<HttpRequestException>(() => demo.Send().WaitAsync(Guard));
        Assert.Single(demo.Trace.Attempts);
        Assert.Empty(demo.Trace.Retries);
    }

    [Fact] // D14
    public async Task UnapprovedReplayDoesNotRetryTimedOutPost()
    {
        using var demo = new Demo(DemoScenario.Timeout, replaySafeMock: false);
        var reply = demo.Send();
        await demo.Clock.AdvanceTimerAsync(ResiliencePolicy.AttemptTimeout);
        await Assert.ThrowsAsync<TimeoutRejectedException>(() => reply.WaitAsync(Guard));
        Assert.Single(demo.Trace.Attempts);
        Assert.Empty(demo.Trace.Retries);
    }

    private sealed class Demo : IDisposable
    {
        public ControlledClock Clock { get; } = new();
        public DemoTrace Trace { get; }
        private readonly IHost host;
        private readonly IServiceScope scope;

        public Demo(DemoScenario scenario, bool replaySafeMock = true, bool useJitter = false)
        {
            Trace = new DemoTrace(Clock);
            var builder = Host.CreateApplicationBuilder();
            builder.Logging.ClearProviders();
            builder.Services.AddOfflineDemoClient(new Uri("https://demo.invalid/"),
                scenario, replaySafeMock, Trace, Clock, useJitter);
            host = builder.Build();
            scope = host.Services.CreateScope();
        }
        public Task<string> Send(CancellationToken token = default) =>
            scope.ServiceProvider.GetRequiredService<SupportTicketAssistant>()
                .SuggestReplyAsync("I forgot my demo account password.", token);

        public void Dispose()
        {
            scope.Dispose();
            host.Dispose();
        }
    }
}

using DevCompass.EP08;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Polly.Timeout;

var scenario = DemoScenarios.Parse(args.FirstOrDefault() ?? "success");
bool replaySafeMock = args.Length == 2 && args[1] == "--replay-safe-mock";
if (scenario is null || args.Length > 2 || (args.Length == 2 && !replaySafeMock))
{
    Console.WriteLine("Usage: dotnet run -- <scenario> [--replay-safe-mock]");
    return 2;
}

var clock = TimeProvider.System;
var trace = new DemoTrace(clock);
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    ContentRootPath = AppContext.BaseDirectory
});
builder.Logging.ClearProviders();
var baseAddress = new Uri(builder.Configuration["Ai:BaseAddress"]
    ?? throw new InvalidOperationException("Set Ai:BaseAddress in configuration."));
builder.Services.AddOfflineDemoClient(baseAddress, scenario.Value,
    replaySafeMock, trace, clock);

using IHost host = builder.Build();
using var scope = host.Services.CreateScope();
var assistant = scope.ServiceProvider.GetRequiredService<SupportTicketAssistant>();
using var callerCancellation = new CancellationTokenSource();
try
{
    var replyTask = assistant.SuggestReplyAsync(
        "I forgot my demo account password.", callerCancellation.Token);

    if (scenario is DemoScenario.Cancel or DemoScenario.CancelBackoff)
    {
        var signal = scenario == DemoScenario.Cancel
            ? trace.FirstAttemptStarted.Task
            : trace.FirstRetryScheduled.Task;
        await Task.WhenAny(signal, replyTask);
        if (!replyTask.IsCompleted)
            callerCancellation.Cancel();
    }

    var reply = await replyTask;
    Console.WriteLine($"DRAFT (offline mock): {reply}");
    return 0;
}
catch (OperationCanceledException) when (callerCancellation.IsCancellationRequested)
{
    Console.WriteLine("Request canceled by caller.");
    return 0;
}
catch (TimeoutRejectedException)
{
    Console.WriteLine(trace.TotalBudgetExpired
        ? "Total handler budget expired; no draft."
        : "Attempt timeout; no draft.");
    return 1;
}
catch (OperationCanceledException)
{
    Console.WriteLine("Request canceled by the service.");
    return 1;
}
catch (AiServiceException ex)
{
    Console.WriteLine(ex.Message);
    return 1;
}
catch (HttpRequestException)
{
    Console.WriteLine("Unable to reach AI service.");
    return 1;
}
finally
{
    Console.WriteLine($"Attempts: {trace.Attempts.Count}");
}

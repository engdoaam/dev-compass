using DevCompass.EP07;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

DemoScenario? selected = (args.FirstOrDefault() ?? "success") switch
{
    "success" => DemoScenario.Success,
    "unavailable" => DemoScenario.Unavailable,
    "cancel" => DemoScenario.Cancel,
    _ => null
};
if (selected is not DemoScenario scenario)
{
    Console.WriteLine("Usage: dotnet run -- [success|unavailable|cancel]");
    return 2;
}

var requestStarted = new TaskCompletionSource(
    TaskCreationOptions.RunContinuationsAsynchronously);

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    ContentRootPath = AppContext.BaseDirectory
});
builder.Logging.ClearProviders();

var baseAddress = new Uri(builder.Configuration["Ai:BaseAddress"]
    ?? throw new InvalidOperationException("Set Ai:BaseAddress in configuration."));
builder.Services.AddHttpClient<IAiService, AiClient>(client =>
{
    client.BaseAddress = baseAddress;
})
.ConfigurePrimaryHttpMessageHandler(() =>
    new MockAiHandler(scenario, requestStarted));

builder.Services.AddTransient<SupportTicketAssistant>();
using IHost host = builder.Build();
using var scope = host.Services.CreateScope();
var assistant = scope.ServiceProvider.GetRequiredService<SupportTicketAssistant>();

using var callerCancellation = new CancellationTokenSource();
try
{
    var replyTask = assistant.SuggestReplyAsync(
        "I forgot my demo account password.", callerCancellation.Token);

    if (scenario == DemoScenario.Cancel)
    {
        await Task.WhenAny(requestStarted.Task, replyTask);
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
catch (OperationCanceledException)
{
    Console.WriteLine("Request timed out or was canceled by the service.");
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
